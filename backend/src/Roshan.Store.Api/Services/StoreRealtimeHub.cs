using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Roshan.Store.Api.Services;

[Authorize]
public sealed class StoreRealtimeHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var customerId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(customerId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"customer:{customerId}");
        if (Context.User?.IsInRole("Admin") == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        await base.OnConnectedAsync();
    }
}
