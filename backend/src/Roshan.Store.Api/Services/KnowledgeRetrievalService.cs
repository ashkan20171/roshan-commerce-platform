using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Services;

public sealed record KnowledgeHit(int Id, string Title, string Category, string Content, double Score);

public sealed class KnowledgeRetrievalService(RoshanDbContext db, IHttpClientFactory clients, IConfiguration configuration, ILogger<KnowledgeRetrievalService> logger)
{
    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(string query, int take, CancellationToken ct)
    {
        var articles = await db.KnowledgeArticles.AsNoTracking().Where(x => x.IsPublished).ToListAsync(ct);
        if (articles.Count == 0) return [];
        var queryVector = await EmbedAsync(query, ct);
        if (queryVector is { Length: > 0 })
        {
            var semantic = articles.Select(a => new { Article = a, Vector = ParseVector(a.EmbeddingJson) })
                .Where(x => x.Vector is { Length: > 0 } && x.Vector.Length == queryVector.Length)
                .Select(x => new KnowledgeHit(x.Article.Id, x.Article.Title, x.Article.Category, x.Article.Content, Cosine(queryVector, x.Vector!)))
                .Where(x => x.Score > 0.15).OrderByDescending(x => x.Score).Take(take).ToList();
            if (semantic.Count > 0) return semantic;
        }
        var tokens = Tokens(query);
        return articles.Select(a => new KnowledgeHit(a.Id, a.Title, a.Category, a.Content,
                tokens.Sum(t => (Normalize(a.Title).Contains(t) ? 3d : 0d) + (Normalize(a.Content).Contains(t) ? 1d : 0d))))
            .Where(x => x.Score > 0).OrderByDescending(x => x.Score).Take(take).ToList();
    }

    public async Task<string?> CreateEmbeddingJsonAsync(string text, CancellationToken ct)
    {
        var vector = await EmbedAsync(text, ct);
        return vector is null ? null : JsonSerializer.Serialize(vector);
    }

    private async Task<float[]?> EmbedAsync(string input, CancellationToken ct)
    {
        var key = configuration["AI:ApiKey"];
        var baseUrl = configuration["AI:BaseUrl"] ?? "https://api.openai.com/v1/";
        var model = configuration["AI:EmbeddingModel"] ?? "text-embedding-3-small";
        if (string.IsNullOrWhiteSpace(key) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps) return null;
        try
        {
            var endpoint = new Uri(baseUri.ToString().TrimEnd('/') + "/embeddings");
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            request.Content = new StringContent(JsonSerializer.Serialize(new { model, input = input.Length > 8000 ? input[..8000] : input }), Encoding.UTF8, "application/json");
            using var response = await clients.CreateClient("shopping-ai").SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return doc.RootElement.GetProperty("data")[0].GetProperty("embedding").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        }
        catch (Exception ex) when ((ex is HttpRequestException or JsonException or InvalidOperationException) || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogDebug("Embedding unavailable; lexical retrieval will be used.");
            return null;
        }
    }

    private static float[]? ParseVector(string? json) { try { return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<float[]>(json); } catch (JsonException) { return null; } }
    private static double Cosine(float[] a, float[] b) { double dot=0, aa=0, bb=0; for(var i=0;i<a.Length;i++){dot+=a[i]*b[i];aa+=a[i]*a[i];bb+=b[i]*b[i];} return aa==0||bb==0?0:dot/(Math.Sqrt(aa)*Math.Sqrt(bb)); }
    private static string Normalize(string s) => s.ToLowerInvariant().Replace("ي","ی").Replace("ك","ک").Replace('‌',' ').Trim();
    private static string[] Tokens(string s) => Normalize(s).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x=>x.Length>1).Distinct().Take(20).ToArray();
}
