using System;

namespace Citrine.Shared.Models;

public class NotificationDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? SenderName { get; set; }
    public string? RecipientName { get; set; }
}

public class SendNotificationRequest
{
    public int? EmployeeId { get; set; } // Null implies Broadcast
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Type { get; set; }
}
