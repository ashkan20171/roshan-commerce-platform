using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/accounting")]
public sealed class AccountingPeriodsController(RoshanDbContext db, AccountingPostingService posting) : ControllerBase
{
    [HttpGet("periods")]
    public async Task<IActionResult> Periods(CancellationToken ct) => Ok(await db.FiscalPeriods.AsNoTracking().OrderByDescending(x => x.StartsOn)
        .Select(x => new { x.Id, x.Name, x.StartsOn, x.EndsOn, x.Status, x.CreatedAtUtc, x.ClosedAtUtc, x.ClosedBy }).ToListAsync(ct));

    [HttpPost("periods")]
    public async Task<IActionResult> CreatePeriod(CreateFiscalPeriodRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim(); var start = request.StartsOn.Date; var end = request.EndsOn.Date;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || end < start || (end - start).TotalDays > 370) return BadRequest(new { message = "نام یا بازه دوره مالی معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.FiscalPeriods.AnyAsync(x => start <= x.EndsOn && end >= x.StartsOn, ct)) return Conflict(new { message = "بازه دوره با دوره مالی دیگری هم‌پوشانی دارد." });
        var period = new FiscalPeriod { Name = name, StartsOn = start, EndsOn = end }; db.FiscalPeriods.Add(period); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Created($"api/admin/accounting/periods/{period.Id}", new { period.Id, period.Name, period.StartsOn, period.EndsOn, period.Status });
    }

    [HttpPost("periods/{id:int}/close")]
    public async Task<IActionResult> ClosePeriod(int id, CancellationToken ct)
    {
        var period = await db.FiscalPeriods.FirstOrDefaultAsync(x => x.Id == id, ct); if (period is null) return NotFound();
        if (period.Status != "Open") return Conflict(new { message = "این دوره قبلاً بسته شده است." });
        var sync = await posting.SyncAsync(period.StartsOn, period.EndsOn, ct);
        if (sync.DeferredEvents > 0) return Conflict(new { message = "برخی رویدادهای عملیاتی هنوز به سند تبدیل نشده‌اند؛ ابتدا علت را بررسی کنید.", sync.CreatedEntries, sync.DeferredEvents });
        await using var closeTx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        period = await db.FiscalPeriods.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (period is null) return NotFound();
        if (period.Status != "Open") return Conflict(new { message = "این دوره هم‌زمان بسته شده است." });
        var totals = await db.JournalLines.AsNoTracking().Where(x => x.JournalEntry!.Status == "Posted" && x.JournalEntry.EntryDate >= period.StartsOn && x.JournalEntry.EntryDate <= period.EndsOn)
            .GroupBy(_ => 1).Select(g => new { Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).FirstOrDefaultAsync(ct);
        if (totals is not null && decimal.Round(totals.Debit, 2) != decimal.Round(totals.Credit, 2)) return Conflict(new { message = "تراز دفتر کل برقرار نیست و دوره بسته نشد." });
        period.Status = "Closed"; period.ClosedAtUtc = DateTime.UtcNow; period.ClosedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "admin";
        await db.SaveChangesAsync(ct); await closeTx.CommitAsync(ct);
        return Ok(new { period.Id, period.Status, period.ClosedAtUtc, sync.CreatedEntries, message = "دوره مالی بسته شد. ثبت سند جدید در این بازه مسدود خواهد بود." });
    }

    [HttpPost("sync-operational-events")]
    public async Task<IActionResult> SyncOperationalEvents([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && to.Value.Date < from.Value.Date) return BadRequest(new { message = "بازه تاریخ نامعتبر است." });
        try { var result = await posting.SyncAsync(from, to, ct); return Ok(new { result.CreatedEntries, result.DeferredEvents, message = "همگام‌سازی رویدادهای مالی انجام شد؛ موارد معوق نیازمند دوره باز یا بررسی دستی هستند." }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}

public sealed record CreateFiscalPeriodRequest(string? Name, DateTime StartsOn, DateTime EndsOn);
