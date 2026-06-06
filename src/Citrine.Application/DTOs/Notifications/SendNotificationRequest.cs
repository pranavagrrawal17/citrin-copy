using System;

namespace Citrine.Application.DTOs.Notifications;

public class SendNotificationRequest
{
    public int? EmployeeId { get; set; } // Null implies Broadcast
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Type { get; set; }
}
