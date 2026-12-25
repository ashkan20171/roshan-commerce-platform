using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Services;

public sealed record AiAgentRoute(string Name, string DisplayName, string AllowedTools);

/// <summary>Deterministic router. It selects a narrow, read-only capability set; it never executes mutations.</summary>
public sealed class AiAgentRouter
{
    public AiAgentRoute Route(string message)
    {
        var text = message.ToLowerInvariant();
        if (new[] { "سفارش", "پیگیری", "مرسوله", "رهگیری", "کد رهگیری", "order", "tracking" }.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new("orders", "عامل پیگیری سفارش", "own-orders.read, faq.search");
        if (new[] { "قیمت", "موجودی", "محصول", "پیشنهاد", "خرید", "رنگ", "سایز", "product", "price" }.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new("shopping", "عامل راهنمای خرید", "catalog.search, faq.search");
        return new("support", "عامل پشتیبانی", "faq.search, human-escalation");
    }
}

public sealed class AiUsageBudgetService(RoshanDbContext db, IConfiguration configuration)
{
    public async Task<bool> CanUseGenerativeAsync(int customerId, CancellationToken ct)
    {
        var start = DateTime.UtcNow.Date;
        var perUserLimit = Math.Clamp(configuration.GetValue("AI:Limits:MaxGenerativeRequestsPerUserPerDay", 25), 1, 500);
        var globalLimit = Math.Clamp(configuration.GetValue("AI:Limits:MaxGenerativeRequestsPerDay", 1000), 1, 20000);
        var dailyBudget = Math.Max(0m, configuration.GetValue("AI:Limits:EstimatedDailyBudgetUsd", 5m));
        var userCount = await db.AiUsageLogs.CountAsync(x => x.CustomerId == customerId && x.CreatedAtUtc >= start && x.Provider == "openai-compatible", ct);
        if (userCount >= perUserLimit) return false;
        var global = db.AiUsageLogs.Where(x => x.CreatedAtUtc >= start && x.Provider == "openai-compatible");
        if (await global.CountAsync(ct) >= globalLimit) return false;
        var estimatedSpend = await global.SumAsync(x => (decimal?)x.EstimatedCostUsd, ct) ?? 0m;
        return estimatedSpend < dailyBudget;
    }

    public decimal EstimateCostUsd(int inputTokens, int outputTokens)
    {
        var inputRate = Math.Max(0m, configuration.GetValue("AI:CostPer1KInputTokensUsd", 0.00015m));
        var outputRate = Math.Max(0m, configuration.GetValue("AI:CostPer1KOutputTokensUsd", 0.0006m));
        return Math.Round((inputTokens / 1000m * inputRate) + (outputTokens / 1000m * outputRate), 8);
    }
}
