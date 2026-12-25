using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/assistant/conversations")]
public sealed class AssistantConversationsController(RoshanDbContext db, KnowledgeRetrievalService retrieval, ShoppingAssistantService assistant, IConfiguration configuration, AiAgentRouter agentRouter, AiUsageBudgetService usageBudget, IHubContext<StoreRealtimeHub> hub) : ControllerBase
{
    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static string StatusLabel(string status) => status switch
    {
        "PendingPayment" => "در انتظار پرداخت", "Paid" => "پرداخت‌شده", "Processing" => "در حال آماده‌سازی",
        "Shipped" => "ارسال‌شده", "Delivered" => "تحویل‌شده", "Cancelled" => "لغوشده", _ => status
    };

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.AssistantConversations.AsNoTracking()
        .Where(x => x.CustomerId == CustomerId).OrderByDescending(x => x.UpdatedAtUtc)
        .Select(x => new { x.Id, x.Title, x.CreatedAtUtc, x.UpdatedAtUtc, messageCount = x.Messages.Count }).Take(50).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var count = await db.AssistantConversations.CountAsync(x => x.CustomerId == CustomerId, ct);
        if (count >= 100) return Conflict(new { message = "حداکثر ۱۰۰ گفت‌وگو برای هر حساب قابل نگهداری است." });
        var conversation = new AssistantConversation { CustomerId = CustomerId };
        db.AssistantConversations.Add(conversation);
        await db.SaveChangesAsync(ct);
        return Ok(new { conversation.Id, conversation.Title, conversation.CreatedAtUtc });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var conversation = await db.AssistantConversations.AsNoTracking().Where(x => x.Id == id && x.CustomerId == CustomerId)
            .Select(x => new { x.Id, x.Title, x.CreatedAtUtc, messages = x.Messages.OrderBy(m => m.CreatedAtUtc).Select(m => new { m.Id, m.Role, m.Content, m.Engine, m.CreatedAtUtc }) }).FirstOrDefaultAsync(ct);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var conversation = await db.AssistantConversations.FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == CustomerId, ct);
        if (conversation is null) return NotFound();
        db.AssistantConversations.Remove(conversation);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/messages")]
    [EnableRateLimiting("assistant")]
    public async Task<IActionResult> Send(Guid id, AssistantChatRequest request, CancellationToken ct)
    {
        var text = request.Message?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000) return BadRequest(new { message = "پیام باید بین ۱ تا ۲۰۰۰ نویسه باشد." });
        var conversation = await db.AssistantConversations.FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == CustomerId, ct);
        if (conversation is null) return NotFound();
        var existingMessages = await db.AssistantMessages.CountAsync(x => x.ConversationId == id, ct);
        if (existingMessages >= 500) return Conflict(new { message = "این گفت‌وگو به سقف پیام رسیده است؛ یک گفت‌وگوی جدید ایجاد کن." });
        var history = await db.AssistantMessages.AsNoTracking().Where(x => x.ConversationId == id).OrderByDescending(x => x.CreatedAtUtc).Take(10)
            .OrderBy(x => x.CreatedAtUtc).Select(x => new { x.Role, x.Content }).ToListAsync(ct);
        var stopwatch = Stopwatch.StartNew();
        var userMessage = new AssistantMessage { ConversationId = id, Role = "user", Content = text };
        db.AssistantMessages.Add(userMessage);
        var route = agentRouter.Route(text);
        var hits = await retrieval.SearchAsync(text, 5, ct);
        var needsOrderContext = route.Name == "orders";
        List<AssistantOrderContext> orderContext = needsOrderContext
            ? await db.Orders.AsNoTracking().Where(x => x.CustomerId == CustomerId)
                .OrderByDescending(x => x.CreatedAtUtc).Take(5)
                .Select(x => new AssistantOrderContext(x.OrderNumber, x.Status, x.CreatedAtUtc, x.ShippingProvider, x.TrackingNumber))
                .ToListAsync(ct)
            : new List<AssistantOrderContext>();
        var productContext = new List<AssistantProductContext>();
        if (route.Name == "shopping")
        {
            var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "برای", "میخوام", "می‌خوام", "یک", "این", "اون", "محصول", "خرید", "لطفا", "لطفاً", "راهنمایی" };
            var terms = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => x.Length >= 3 && !stopWords.Contains(x)).Distinct().Take(5).ToArray();
            var productsQuery = db.Products.AsNoTracking().Where(x => x.IsActive && x.StockQuantity > 0);
            var firstTerm = terms.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(firstTerm)) productsQuery = productsQuery.Where(x => x.Name.Contains(firstTerm) || x.Description.Contains(firstTerm));
            productContext = await productsQuery.OrderByDescending(x => x.IsFeatured).ThenBy(x => x.Name).Take(5)
                .Select(x => new AssistantProductContext(x.Name, x.Description, x.Price, x.Tone, x.StockQuantity)).ToListAsync(ct);
        }
        var context = "ابزارهای مجاز این عامل (فقط خواندنی): " + route.AllowedTools + "\nمقالات راهنما:\n" + string.Join("\n---\n", hits.Select(x => $"عنوان: {x.Title}\nدسته: {x.Category}\nمتن: {x.Content}"))
            + (productContext.Count > 0 ? "\n\nمحصولات عمومی منطبق:\n" + System.Text.Json.JsonSerializer.Serialize(productContext) : "")
            + (needsOrderContext ? "\n\nخلاصه سفارش‌های متعلق به کاربر احراز هویت‌شده (صرفاً جهت پاسخ‌گویی؛ هیچ عملیاتی مجاز نیست):\n" + System.Text.Json.JsonSerializer.Serialize(orderContext) : "\nاطلاعات سفارش برای این پرسش بازیابی نشده است.");
        var orderSummary = orderContext.Count == 0 ? "" : string.Join("؛ ", orderContext.Select(x => $"سفارش {x.OrderNumber}: {StatusLabel(x.Status)}" + (string.IsNullOrWhiteSpace(x.TrackingNumber) ? "" : $"، کد رهگیری {x.TrackingNumber}")));
        var fallback = needsOrderContext && orderContext.Count > 0
            ? "وضعیت سفارش‌های اخیرت: " + orderSummary + (hits.Count > 0 ? "\nراهنمای مرتبط: " + hits[0].Content : "")
            : route.Name == "shopping" && productContext.Count > 0
                ? "چند محصول موجود و مرتبط در کاتالوگ پیدا کردم:\n" + string.Join("\n", productContext.Select(x => $"{x.Name} — {x.Price:N0} تومان؛ {x.Tone}")) + "\nبرای جزئیات و قیمت نهایی، صفحه هر محصول را بررسی کن."
                : hits.Count > 0 ? $"بر اساس راهنمای فروشگاه، {hits[0].Content} اگر اطلاعات کافی نیست، از بخش پشتیبانی انسانی پیگیری کن."
                : "برای این پرسش در راهنمای فروشگاه اطلاعات کافی پیدا نکردم. لطفاً از بخش پشتیبانی انسانی پیگیری کن.";
        var prior = history.Select(x => (x.Role, x.Content)).ToList();
        var allowedByBudget = await usageBudget.CanUseGenerativeAsync(CustomerId, ct);
        var generated = allowedByBudget
            ? await assistant.GenerateSupportAnswerAsync(text, prior, context, fallback, route.DisplayName, ct)
            : new ShoppingAssistantResult(fallback, "daily-budget-fallback", false);
        var reply = new AssistantMessage { ConversationId = id, Role = "assistant", Content = generated.Answer, Engine = generated.Engine };
        db.AssistantMessages.Add(reply);
        conversation.UpdatedAtUtc = DateTime.UtcNow;
        if (conversation.Title == "گفت‌وگوی جدید") conversation.Title = text.Length > 110 ? text[..110] : text;
        stopwatch.Stop();
        var estimatedInputTokens = Math.Max(1, (text.Length + context.Length + prior.Sum(x => x.Content.Length)) / 4);
        var estimatedOutputTokens = Math.Max(1, generated.Answer.Length / 4);
        var estimatedCost = generated.IsGenerativeAi ? usageBudget.EstimateCostUsd(estimatedInputTokens, estimatedOutputTokens) : 0m;
        db.AiUsageLogs.Add(new AiUsageLog { CustomerId = CustomerId, ConversationId = id, Provider = generated.IsGenerativeAi ? "openai-compatible" : "fallback", Model = generated.IsGenerativeAi ? (configuration["AI:Model"] ?? "configured-model") : "rules", PromptCharacters = text.Length, ContextChunks = hits.Count, DurationMs = stopwatch.ElapsedMilliseconds, Succeeded = true, AgentName = route.Name, EstimatedInputTokens = generated.IsGenerativeAi ? estimatedInputTokens : 0, EstimatedOutputTokens = generated.IsGenerativeAi ? estimatedOutputTokens : 0, EstimatedCostUsd = estimatedCost });
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"customer:{CustomerId}").SendAsync("assistant.message", new { conversationId = id, messageId = reply.Id, answer = reply.Content, engine = reply.Engine, agent = route.Name, createdAtUtc = reply.CreatedAtUtc }, ct);
        return Ok(new { conversationId = id, messageId = reply.Id, answer = reply.Content, engine = reply.Engine, agent = route.Name, agentDisplayName = route.DisplayName, isGenerativeAi = generated.IsGenerativeAi, budgetFallback = !allowedByBudget, knowledgeSources = hits.Select(x => new { x.Id, x.Title, x.Category }) });
    }

    [HttpPost("feedback")]
    public async Task<IActionResult> Feedback(AssistantFeedbackRequest request, CancellationToken ct)
    {
        if (request.Rating is < 1 or > 5 || request.Comment?.Length > 500) return BadRequest(new { message = "امتیاز یا توضیح معتبر نیست." });
        var message = await db.AssistantMessages.Include(x => x.Conversation).FirstOrDefaultAsync(x => x.Id == request.MessageId && x.Role == "assistant" && x.Conversation!.CustomerId == CustomerId, ct);
        if (message is null) return NotFound();
        if (await db.AssistantFeedback.AnyAsync(x => x.MessageId == message.Id && x.CustomerId == CustomerId, ct)) return Conflict(new { message = "برای این پاسخ قبلاً بازخورد ثبت شده است." });
        db.AssistantFeedback.Add(new AssistantFeedback { MessageId = message.Id, CustomerId = CustomerId, Rating = request.Rating, Comment = request.Comment?.Trim() });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "بازخورد ثبت شد. سپاسگزاریم." });
    }
}

public sealed record AssistantOrderContext(string OrderNumber, string Status, DateTime CreatedAtUtc, string? ShippingProvider, string? TrackingNumber);
public sealed record AssistantProductContext(string Name, string Description, decimal Price, string Tone, int StockQuantity);
public sealed record AssistantChatRequest(string Message);
public sealed record AssistantFeedbackRequest(long MessageId, int Rating, string? Comment);

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin/ai")]
public sealed class AdminAiController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("usage")]
    public async Task<IActionResult> Usage(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-30);
        var logs = db.AiUsageLogs.AsNoTracking().Where(x => x.CreatedAtUtc >= since);
        var total = await logs.CountAsync(ct);
        var generative = await logs.CountAsync(x => x.Provider == "openai-compatible", ct);
        var avg = total == 0 ? 0 : await logs.AverageAsync(x => (double)x.DurationMs, ct);
        var estimatedCostUsd = await logs.SumAsync(x => x.EstimatedCostUsd, ct);
        var estimatedInputTokens = await logs.SumAsync(x => x.EstimatedInputTokens, ct);
        var estimatedOutputTokens = await logs.SumAsync(x => x.EstimatedOutputTokens, ct);
        var agents = await logs.GroupBy(x => x.AgentName).Select(g => new { agent = g.Key, requests = g.Count(), estimatedCostUsd = g.Sum(x => x.EstimatedCostUsd) }).ToListAsync(ct);
        var feedback = await db.AssistantFeedback.AsNoTracking().Where(x => x.CreatedAtUtc >= since).Select(x => x.Rating).ToListAsync(ct);
        var daily = await logs.GroupBy(x => x.CreatedAtUtc.Date).OrderBy(x => x.Key).Select(g => new { date = g.Key, requests = g.Count(), generative = g.Count(x => x.Provider == "openai-compatible"), failures = g.Count(x => !x.Succeeded) }).ToListAsync(ct);
        return Ok(new { periodDays = 30, totalRequests = total, generativeRequests = generative, fallbackRequests = total-generative, averageDurationMs = Math.Round(avg), estimatedCostUsd, estimatedInputTokens, estimatedOutputTokens, agents, feedbackCount = feedback.Count, averageRating = feedback.Count == 0 ? 0 : Math.Round(feedback.Average(), 2), daily });
    }

    [HttpGet("knowledge")]
    public async Task<IActionResult> Knowledge(CancellationToken ct) => Ok(await db.KnowledgeArticles.AsNoTracking().OrderByDescending(x => x.UpdatedAtUtc).Select(x => new { x.Id, x.Title, x.Category, x.IsPublished, x.CreatedAtUtc, x.UpdatedAtUtc }).Take(200).ToListAsync(ct));

    [HttpPost("knowledge")]
    public async Task<IActionResult> Create(KnowledgeArticleRequest request, [FromServices] KnowledgeRetrievalService retrieval, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 180 || string.IsNullOrWhiteSpace(request.Content) || request.Content.Length > 12000 || string.IsNullOrWhiteSpace(request.Category) || request.Category.Length > 50) return BadRequest(new { message = "عنوان، دسته و متن مقاله را بررسی کن." });
        var article = new KnowledgeArticle { Title = request.Title.Trim(), Category = request.Category.Trim(), Content = request.Content.Trim(), IsPublished = request.IsPublished };
        article.EmbeddingJson = await retrieval.CreateEmbeddingJsonAsync(article.Title + "\n" + article.Content, ct);
        db.KnowledgeArticles.Add(article);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Knowledge), new { id = article.Id }, new { article.Id, article.Title, article.IsPublished, hasEmbedding = article.EmbeddingJson is not null });
    }

    [HttpPut("knowledge/{id:int}")]
    public async Task<IActionResult> Update(int id, KnowledgeArticleRequest request, [FromServices] KnowledgeRetrievalService retrieval, CancellationToken ct)
    {
        var article = await db.KnowledgeArticles.FindAsync([id], ct);
        if (article is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 180 || string.IsNullOrWhiteSpace(request.Content) || request.Content.Length > 12000 || string.IsNullOrWhiteSpace(request.Category) || request.Category.Length > 50) return BadRequest();
        article.Title=request.Title.Trim(); article.Category=request.Category.Trim(); article.Content=request.Content.Trim(); article.IsPublished=request.IsPublished; article.UpdatedAtUtc=DateTime.UtcNow;
        article.EmbeddingJson = await retrieval.CreateEmbeddingJsonAsync(article.Title + "\n" + article.Content, ct);
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("knowledge/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var article = await db.KnowledgeArticles.FindAsync([id], ct); if (article is null) return NotFound();
        db.KnowledgeArticles.Remove(article); await db.SaveChangesAsync(ct); return NoContent();
    }
}
public sealed record KnowledgeArticleRequest(string Title, string Category, string Content, bool IsPublished);
