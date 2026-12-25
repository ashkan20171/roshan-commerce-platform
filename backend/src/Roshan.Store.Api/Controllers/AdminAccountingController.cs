using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/accounting")]
public sealed class AdminAccountingController(RoshanDbContext db) : ControllerBase
{
    private static readonly string[] AccountTypes = ["Asset", "Liability", "Equity", "Revenue", "Expense"];

    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts(CancellationToken ct)
    {
        var defaults = new[]
        {
            new ChartOfAccount { Code="1000", Name="دارایی‌ها", AccountType="Asset" },
            new ChartOfAccount { Code="1100", Name="صندوق و بانک", AccountType="Asset", ParentAccountId=null },
            new ChartOfAccount { Code="1150", Name="مطالبات از درگاه پرداخت", AccountType="Asset" },
            new ChartOfAccount { Code="1200", Name="حساب‌های دریافتنی", AccountType="Asset" },
            new ChartOfAccount { Code="1300", Name="موجودی کالا", AccountType="Asset" },
            new ChartOfAccount { Code="2000", Name="بدهی‌ها", AccountType="Liability" },
            new ChartOfAccount { Code="2100", Name="حساب‌های پرداختنی", AccountType="Liability" },
            new ChartOfAccount { Code="2200", Name="بدهی به فروشندگان", AccountType="Liability" },
            new ChartOfAccount { Code="3000", Name="حقوق مالکانه", AccountType="Equity" },
            new ChartOfAccount { Code="3100", Name="سود و زیان انباشته", AccountType="Equity" },
            new ChartOfAccount { Code="4000", Name="درآمد فروش / برگشت از فروش", AccountType="Revenue" },
            new ChartOfAccount { Code="4100", Name="درآمد کمیسیون", AccountType="Revenue" },
            new ChartOfAccount { Code="5000", Name="بهای تمام‌شده کالای فروش‌رفته", AccountType="Expense" },
            new ChartOfAccount { Code="5100", Name="هزینه ارسال", AccountType="Expense" },
            new ChartOfAccount { Code="5200", Name="هزینه‌های عملیاتی", AccountType="Expense" }
        };
        foreach (var item in defaults)
            if (!await db.ChartOfAccounts.AnyAsync(x => x.Code == item.Code, ct)) db.ChartOfAccounts.Add(item);
        await db.SaveChangesAsync(ct);
        return Ok(await db.ChartOfAccounts.AsNoTracking().OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.AccountType, x.ParentAccountId, x.IsActive }).ToListAsync(ct));
    }

    [HttpPost("accounts")]
    public async Task<IActionResult> CreateAccount(CreateAccountRequest request, CancellationToken ct)
    {
        var code = request.Code?.Trim(); var name = request.Name?.Trim(); var type = request.AccountType?.Trim();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 20 || string.IsNullOrWhiteSpace(name) || name.Length > 160 || !AccountTypes.Contains(type))
            return BadRequest(new { message = "کد، نام یا ماهیت حساب معتبر نیست." });
        if (await db.ChartOfAccounts.AnyAsync(x => x.Code == code, ct)) return Conflict(new { message = "کد حساب تکراری است." });
        if (request.ParentAccountId.HasValue && !await db.ChartOfAccounts.AnyAsync(x => x.Id == request.ParentAccountId && x.IsActive, ct))
            return BadRequest(new { message = "حساب کل والد معتبر نیست." });
        var account = new ChartOfAccount { Code = code, Name = name, AccountType = type!, ParentAccountId = request.ParentAccountId };
        db.ChartOfAccounts.Add(account); await db.SaveChangesAsync(ct);
        return Created($"api/admin/accounting/accounts/{account.Id}", new { account.Id, account.Code, account.Name, account.AccountType });
    }

    [HttpGet("journal-entries")]
    public async Task<IActionResult> JournalEntries([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var query = db.JournalEntries.AsNoTracking().Where(x => x.Status == "Posted");
        if (from.HasValue) query = query.Where(x => x.EntryDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(x => x.EntryDate < to.Value.Date.AddDays(1));
        return Ok(await query.OrderByDescending(x => x.EntryDate).ThenByDescending(x => x.Id).Take(500)
            .Select(x => new { x.Id, x.EntryNumber, x.EntryDate, x.Description, x.SourceType, x.SourceReference,
                Debit = x.Lines.Sum(l => l.Debit), Credit = x.Lines.Sum(l => l.Credit), x.PostedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("journal-entries")]
    public async Task<IActionResult> PostJournalEntry(CreateJournalEntryRequest request, CancellationToken ct)
    {
        var key = request.IdempotencyKey?.Trim();
        if (string.IsNullOrWhiteSpace(key) || key.Length > 100 || string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 500 ||
            (request.SourceType?.Length ?? 0) > 40 || (request.SourceReference?.Length ?? 0) > 120 || request.Lines is null || request.Lines.Count < 2 || request.Lines.Count > 100)
            return BadRequest(new { message = "اطلاعات سند حسابداری معتبر نیست؛ کلید یکتای درخواست الزامی است." });
        var entryDate = (request.EntryDate ?? DateTime.UtcNow).Date;
        if (await db.FiscalPeriods.AnyAsync(x => x.Status == "Closed" && x.StartsOn <= entryDate && x.EndsOn >= entryDate, ct))
            return Conflict(new { message = "ثبت سند در دوره مالی بسته‌شده مجاز نیست." });
        var existing = await db.JournalEntries.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == key, ct);
        if (existing is not null) return Ok(new { existing.Id, existing.EntryNumber, existing.Status, duplicate = true });
        var lines = request.Lines;
        if (lines.Any(x => x.AccountId <= 0 || x.Debit < 0 || x.Credit < 0 || (x.Debit > 0 && x.Credit > 0) || (x.Debit == 0 && x.Credit == 0) || x.Memo?.Length > 300))
            return BadRequest(new { message = "هر ردیف باید فقط بدهکار یا بستانکار و دارای مبلغ مثبت باشد." });
        var debit = decimal.Round(lines.Sum(x => x.Debit), 2);
        var credit = decimal.Round(lines.Sum(x => x.Credit), 2);
        if (debit <= 0 || debit != credit) return BadRequest(new { message = "سند تراز نیست؛ جمع بدهکار و بستانکار باید برابر و بیشتر از صفر باشد." });
        var ids = lines.Select(x => x.AccountId).Distinct().ToArray();
        var accounts = await db.ChartOfAccounts.Where(x => ids.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync(ct);
        if (accounts.Count != ids.Length) return BadRequest(new { message = "یک یا چند حساب وجود ندارد یا غیرفعال است." });
        var entry = new JournalEntry
        {
            EntryNumber = $"JV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24],
            EntryDate = entryDate,
            Description = request.Description.Trim(), Status = "Posted", SourceType = string.IsNullOrWhiteSpace(request.SourceType) ? "Manual" : request.SourceType.Trim(),
            SourceReference = request.SourceReference?.Trim() ?? "", IdempotencyKey = key,
            CreatedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "admin", PostedAtUtc = DateTime.UtcNow,
            Lines = lines.Select(x => new JournalLine { AccountId = x.AccountId, Debit = decimal.Round(x.Debit, 2), Credit = decimal.Round(x.Credit, 2), Memo = x.Memo?.Trim() }).ToList()
        };
        db.JournalEntries.Add(entry);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { message = "کلید یکتای سند قبلاً ثبت شده یا محدودیت دیتابیس نقض شده است." }); }
        return Created($"api/admin/accounting/journal-entries/{entry.Id}", new { entry.Id, entry.EntryNumber, entry.Status, debit, credit });
    }

    [HttpGet("trial-balance")]
    public async Task<IActionResult> TrialBalance([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var rows = await Balances(from, to, ct);
        return Ok(new { from, to, rows, totalDebit = rows.Sum(x => x.DebitBalance), totalCredit = rows.Sum(x => x.CreditBalance),
            isBalanced = decimal.Round(rows.Sum(x => x.DebitBalance), 2) == decimal.Round(rows.Sum(x => x.CreditBalance), 2), currency = "TOMAN" });
    }

    [HttpGet("income-statement")]
    public async Task<IActionResult> IncomeStatement([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var rows = await Balances(from, to, ct);
        var revenue = rows.Where(x => x.AccountType == "Revenue").Select(x => new { x.AccountId, x.Code, x.Name, Amount = x.Credit - x.Debit }).ToList();
        var expenses = rows.Where(x => x.AccountType == "Expense").Select(x => new { x.AccountId, x.Code, x.Name, Amount = x.Debit - x.Credit }).ToList();
        var totalRevenue = revenue.Sum(x => x.Amount); var totalExpense = expenses.Sum(x => x.Amount);
        return Ok(new { from, to, revenue, expenses, totalRevenue, totalExpense, netIncome = totalRevenue - totalExpense, currency = "TOMAN",
            note = "گزارش بر مبنای اسناد حسابداری ثبت‌شده تهیه شده است؛ تا زمان ثبت اسناد رویدادهای عملیاتی، لزوماً معادل فروش یا سود واقعی فروشگاه نیست." });
    }

    [HttpGet("balance-sheet")]
    public async Task<IActionResult> BalanceSheet([FromQuery] DateTime? to, CancellationToken ct)
    {
        var rows = await Balances(null, to, ct);
        var assets = rows.Where(x => x.AccountType == "Asset").Select(x => new { x.Code, x.Name, Amount = x.Debit - x.Credit }).ToList();
        var liabilities = rows.Where(x => x.AccountType == "Liability").Select(x => new { x.Code, x.Name, Amount = x.Credit - x.Debit }).ToList();
        var equity = rows.Where(x => x.AccountType == "Equity").Select(x => new { x.Code, x.Name, Amount = x.Credit - x.Debit }).ToList();
        var revenue = rows.Where(x => x.AccountType == "Revenue").Sum(x => x.Credit - x.Debit);
        var expenses = rows.Where(x => x.AccountType == "Expense").Sum(x => x.Debit - x.Credit);
        var currentProfit = revenue - expenses;
        var totalAssets = assets.Sum(x => x.Amount); var totalLiabilities = liabilities.Sum(x => x.Amount); var totalEquity = equity.Sum(x => x.Amount) + currentProfit;
        return Ok(new { asOf = to, assets, liabilities, equity, currentProfit, totalAssets, totalLiabilities, totalEquity,
            isBalanced = decimal.Round(totalAssets, 2) == decimal.Round(totalLiabilities + totalEquity, 2), currency = "TOMAN" });
    }

    private async Task<List<AccountBalance>> Balances(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var query = db.JournalLines.AsNoTracking().Where(x => x.JournalEntry!.Status == "Posted");
        if (from.HasValue) query = query.Where(x => x.JournalEntry!.EntryDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(x => x.JournalEntry!.EntryDate < to.Value.Date.AddDays(1));
        var totals = await query.GroupBy(x => new { x.AccountId, x.Account!.Code, x.Account.Name, x.Account.AccountType })
            .Select(g => new AccountBalance(g.Key.AccountId, g.Key.Code, g.Key.Name, g.Key.AccountType, g.Sum(x => x.Debit), g.Sum(x => x.Credit))).ToListAsync(ct);
        return totals;
    }

    private sealed record AccountBalance(int AccountId, string Code, string Name, string AccountType, decimal Debit, decimal Credit)
    {
        public decimal DebitBalance => Math.Max(0, Debit - Credit);
        public decimal CreditBalance => Math.Max(0, Credit - Debit);
    }
}

public sealed record CreateAccountRequest(string? Code, string? Name, string? AccountType, int? ParentAccountId);
public sealed record JournalLineRequest(int AccountId, decimal Debit, decimal Credit, string? Memo);
public sealed record CreateJournalEntryRequest(string? IdempotencyKey, DateTime? EntryDate, string? Description, string? SourceType, string? SourceReference, List<JournalLineRequest>? Lines);
