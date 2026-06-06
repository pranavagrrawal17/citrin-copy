using System;

namespace Citrine.Application.DTOs.Notifications;

public class NotificationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? SenderName { get; set; }
    public string? RecipientName { get; set; }
}
