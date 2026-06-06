using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Citrine.Shared.Models;

namespace Citrine.API.Hubs;

[Authorize]
public class LocationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var role = Context.User?.FindFirst(ClaimTypes.Role)?.Value;
        if (role == "Admin")
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var role = Context.User?.FindFirst(ClaimTypes.Role)?.Value;
        if (role == "Admin")
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
        }
        await base.OnDisconnectedAsync(exception);
    }

    // Called by employees to broadcast their live location
    public async Task UpdateLocation(LocationPublishDto location)
    {
        var employeeIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(employeeIdStr, out var employeeId))
        {
            location.EmployeeId = employeeId;
            var firstName = Context.User?.FindFirst("FirstName")?.Value ?? "Employee";
            var lastName = Context.User?.FindFirst("LastName")?.Value ?? "";
            location.EmployeeName = $"{firstName} {lastName}".Trim();
            
            // Broadcast location details to all listening Admins
            await Clients.Group("Admins").SendAsync("ReceiveLocationUpdate", location);
        }
    }
}
