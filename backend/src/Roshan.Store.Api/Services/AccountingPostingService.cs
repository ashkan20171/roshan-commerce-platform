using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Services;

/// <summary>Idempotent accounting bridge for verified operational events. It never initiates a bank transfer.</summary>
public sealed class AccountingPostingService(RoshanDbContext db)
{
    private static readonly (string Code, string Name, string Type)[] RequiredAccounts =
    [
        ("1100", "صندوق و بانک", "Asset"),
        ("1150", "مطالبات از درگاه پرداخت", "Asset"),
        ("1200", "حساب‌های دریافتنی مشتریان", "Asset"),
        ("1300", "موجودی کالا", "Asset"),
        ("2200", "بدهی به فروشندگان", "Liability"),
        ("4000", "برگشت از فروش و تعدیلات", "Revenue"),
        ("4100", "درآمد کمیسیون بازارگاه", "Revenue"),
        ("5000", "بهای تمام‌شده کالای فروش‌رفته", "Expense")
    ];

    public async Task<PostingSyncResult> SyncAsync(DateTime? from, DateTime? to, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var accounts = await EnsureAccountsAsync(ct);
        var created = 0; var deferred = 0;
        var start = from?.Date; var endExclusive = to?.Date.AddDays(1);

        var attempts = await db.PaymentAttempts.AsNoTracking()
            .Where(x => x.Status == "Succeeded" || x.Status == "Paid" || x.Status == "Completed")
            .Where(x => x.Amount > 0 && (!start.HasValue || x.CreatedAtUtc >= start.Value) && (!endExclusive.HasValue || x.CreatedAtUtc < endExclusive.Value))
            .OrderBy(x => x.Id).ToListAsync(ct);
        foreach (var item in attempts)
        {
            var key = $"payment:{item.Id}";
            if (await ExistsAsync(key, ct)) continue;
            if (string.IsNullOrWhiteSpace(item.ProviderReference) || item.Provider == "Unconfigured" || !string.Equals(item.Currency, "TOMAN", StringComparison.OrdinalIgnoreCase)) { deferred++; continue; }
            if (!await IsOpenPeriodAsync(item.CreatedAtUtc, ct)) { deferred++; continue; }
            var amount = decimal.Round(item.Amount, 2);
            await AddEntryAsync(key, item.CreatedAtUtc, $"وصول پرداخت سفارش {item.OrderId}", "Payment", item.Id.ToString(),
                [(accounts["1150"], amount, 0m), (accounts["1200"], 0m, amount)], ct);
            created++;
        }

        var groups = await db.VendorOrderGroups.AsNoTracking().Where(x => x.Status == "Delivered" && x.CreditedAtUtc != null)
            .Where(x => !start.HasValue || x.CreditedAtUtc.Value >= start.Value).Where(x => !endExclusive.HasValue || x.CreditedAtUtc.Value < endExclusive.Value)
            .OrderBy(x => x.Id).ToListAsync(ct);
        foreach (var group in groups)
        {
            var key = $"vendor-delivery:{group.Id}";
            if (await ExistsAsync(key, ct)) continue;
            var date = group.CreditedAtUtc ?? group.CreatedAtUtc;
            if (!await IsOpenPeriodAsync(date, ct)) { deferred++; continue; }
            var gross = decimal.Round(group.GrossAmount, 2); var commission = decimal.Round(group.CommissionAmount, 2); var payable = decimal.Round(group.NetAmount, 2);
            if (gross <= 0 || commission < 0 || payable < 0 || decimal.Round(commission + payable, 2) != gross) { deferred++; continue; }
            await AddEntryAsync(key, date, $"شناسایی فروش و کمیسیون سفارش گروهی {group.Id}", "VendorDelivery", group.Id.ToString(),
                [(accounts["1200"], gross, 0m), (accounts["4100"], 0m, commission), (accounts["2200"], 0m, payable)], ct);
            created++;
        }

        var deliveredOrders = await db.Orders.AsNoTracking().Include(x => x.Items)
            .Where(x => x.Status == "Delivered" && x.DeliveredAtUtc != null)
            .Where(x => !start.HasValue || x.DeliveredAtUtc!.Value >= start.Value)
            .Where(x => !endExclusive.HasValue || x.DeliveredAtUtc!.Value < endExclusive.Value)
            .OrderBy(x => x.Id).ToListAsync(ct);
        foreach (var order in deliveredOrders)
        {
            var key = $"inventory-cogs:{order.Id}";
            if (await ExistsAsync(key, ct)) continue;
            var cost = decimal.Round(order.Items.Sum(x => x.CostOfGoodsSnapshot), 2);
            if (cost <= 0) continue;
            var date = order.DeliveredAtUtc ?? order.CreatedAtUtc;
            if (!await IsOpenPeriodAsync(date, ct)) { deferred++; continue; }
            await AddEntryAsync(key, date, $"ثبت بهای تمام‌شده سفارش {order.OrderNumber}", "InventoryCostOfGoods", order.Id.ToString(),
                [(accounts["5000"], cost, 0m), (accounts["1300"], 0m, cost)], ct);
            created++;
        }

        var payouts = await db.VendorPayoutRequests.AsNoTracking().Where(x => x.Status == "Paid" && x.PaidAtUtc != null)
            .Where(x => !start.HasValue || x.PaidAtUtc.Value >= start.Value).Where(x => !endExclusive.HasValue || x.PaidAtUtc.Value < endExclusive.Value)
            .OrderBy(x => x.Id).ToListAsync(ct);
        foreach (var payout in payouts)
        {
            var key = $"vendor-payout:{payout.Id}"; if (await ExistsAsync(key, ct)) continue;
            var date = payout.PaidAtUtc ?? payout.CreatedAtUtc; if (!await IsOpenPeriodAsync(date, ct)) { deferred++; continue; }
            var amount = decimal.Round(payout.Amount, 2); if (amount <= 0) { deferred++; continue; }
            await AddEntryAsync(key, date, $"تسویه فروشنده {payout.VendorId} - درخواست {payout.Id}", "VendorPayout", payout.Id.ToString(),
                [(accounts["2200"], amount, 0m), (accounts["1100"], 0m, amount)], ct); created++;
        }

        var refunds = await db.RefundRequests.AsNoTracking().Where(x => x.Status == "Refunded" && x.RefundedAtUtc != null)
            .Where(x => !start.HasValue || x.RefundedAtUtc.Value >= start.Value).Where(x => !endExclusive.HasValue || x.RefundedAtUtc.Value < endExclusive.Value)
            .OrderBy(x => x.Id).ToListAsync(ct);
        foreach (var refund in refunds)
        {
            var key = $"refund:{refund.Id}"; if (await ExistsAsync(key, ct)) continue;
            if (!string.Equals(refund.Currency, "TOMAN", StringComparison.OrdinalIgnoreCase)) { deferred++; continue; }
            var date = refund.RefundedAtUtc ?? refund.CreatedAtUtc; if (!await IsOpenPeriodAsync(date, ct)) { deferred++; continue; }
            var amount = decimal.Round(refund.Amount, 2); if (amount <= 0) { deferred++; continue; }
            await AddEntryAsync(key, date, $"بازپرداخت سفارش {refund.OrderId} - درخواست {refund.Id}", "Refund", refund.Id.ToString(),
                [(accounts["4000"], amount, 0m), (accounts["1150"], 0m, amount)], ct); created++;
        }

        await tx.CommitAsync(ct);
        return new PostingSyncResult(created, deferred);
    }

    private async Task<Dictionary<string, int>> EnsureAccountsAsync(CancellationToken ct)
    {
        var result = new Dictionary<string, int>();
        foreach (var item in RequiredAccounts)
        {
            var account = await db.ChartOfAccounts.FirstOrDefaultAsync(x => x.Code == item.Code, ct);
            if (account is null) { account = new ChartOfAccount { Code = item.Code, Name = item.Name, AccountType = item.Type }; db.ChartOfAccounts.Add(account); await db.SaveChangesAsync(ct); }
            if (!account.IsActive || account.AccountType != item.Type) throw new InvalidOperationException($"حساب پایه {item.Code} غیرفعال یا دارای ماهیت ناسازگار است.");
            result[item.Code] = account.Id;
        }
        return result;
    }

    private Task<bool> ExistsAsync(string key, CancellationToken ct) => db.JournalEntries.AnyAsync(x => x.IdempotencyKey == key, ct);

    private Task<bool> IsOpenPeriodAsync(DateTime date, CancellationToken ct) => db.FiscalPeriods.AnyAsync(x => x.Status == "Open" && x.StartsOn <= date.Date && x.EndsOn >= date.Date, ct);

    private async Task AddEntryAsync(string key, DateTime date, string description, string sourceType, string sourceReference,
        (int AccountId, decimal Debit, decimal Credit)[] lines, CancellationToken ct)
    {
        var debit = lines.Sum(x => x.Debit); var credit = lines.Sum(x => x.Credit);
        if (debit <= 0 || decimal.Round(debit, 2) != decimal.Round(credit, 2)) throw new InvalidOperationException("رویداد عملیاتی سند متوازن تولید نکرد.");
        db.JournalEntries.Add(new JournalEntry
        {
            EntryNumber = $"AUTO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..32], EntryDate = date.Date,
            Description = description, Status = "Posted", SourceType = sourceType, SourceReference = sourceReference,
            IdempotencyKey = key, CreatedBy = "system:accounting-posting", PostedAtUtc = DateTime.UtcNow,
            Lines = lines.Select(x => new JournalLine { AccountId = x.AccountId, Debit = x.Debit, Credit = x.Credit, Memo = description }).ToList()
        });
        await db.SaveChangesAsync(ct);
    }
}

public sealed record PostingSyncResult(int CreatedEntries, int DeferredEvents);
