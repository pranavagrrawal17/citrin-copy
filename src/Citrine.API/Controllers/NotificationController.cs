using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Citrine.Application.DTOs.Notifications;
using Citrine.Application.Services;

namespace Citrine.API.Controllers;

[Authorize]
public class NotificationController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications()
    {
        bool isAdmin = CurrentUserRole == "Admin" || CurrentUserRole == "HR";
        var notifications = await _notificationService.GetUserNotificationsAsync(CurrentUserId, isAdmin);
        return Ok(new { success = true, data = notifications });
    }

    [HttpPost("send")]
    [Authorize(Roles = "Admin,Manager,HR")]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationRequest request)
    {
        try 
        {
            var result = await _notificationService.SendNotificationAsync(request, CurrentUserId);
            return Ok(new { success = result, message = "Notification sent successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.ToString() });
        }
    }

    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var result = await _notificationService.MarkAsReadAsync(id, CurrentUserId);
        if (result)
            return Ok(new { success = true });
        return BadRequest(new { success = false, message = "Failed to mark as read." });
    }
}
