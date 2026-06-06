using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Citrine.API.Hubs;

[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        // When a user connects, we add them to a group matching their UsersRegistrationId (employee ID)
        // This allows us to target notifications to specific users even if they have multiple devices connected.
        var employeeIdStr = Context.User?.FindFirst("id")?.Value;
        if (!string.IsNullOrEmpty(employeeIdStr))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{employeeIdStr}");
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var employeeIdStr = Context.User?.FindFirst("id")?.Value;
        if (!string.IsNullOrEmpty(employeeIdStr))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{employeeIdStr}");
        }

        await base.OnDisconnectedAsync(exception);
    }
}
