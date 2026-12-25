using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Middleware;

public sealed class AdminAuditMiddleware(RequestDelegate next, ILogger<AdminAuditMiddleware> logger)
{
    private static readonly HashSet<string> MutatingMethods = ["POST", "PUT", "PATCH", "DELETE"];

    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        if (context.User.Identity?.IsAuthenticated != true ||
            !context.User.IsInRole("Admin") ||
            !context.Request.Path.StartsWithSegments("/api/admin") ||
            !MutatingMethods.Contains(context.Request.Method)) return;

        try
        {
            var db = context.RequestServices.GetRequiredService<RoshanDbContext>();
            var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? actorId = int.TryParse(idValue, out var parsed) ? parsed : null;
            var email = context.User.FindFirstValue(ClaimTypes.Email) ?? "";
            db.AdminAuditLogs.Add(new AdminAuditLog
            {
                ActorCustomerId = actorId,
                ActorEmail = email,
                Action = context.Request.Method,
                Resource = context.Request.Path.Value ?? "/",
                StatusCode = context.Response.StatusCode
            });
            await db.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception ex)
        {
            // Audit failures must be visible to operators without changing the original response.
            logger.LogError(ex, "Could not persist admin audit event for {Path}", context.Request.Path);
        }
    }
}
