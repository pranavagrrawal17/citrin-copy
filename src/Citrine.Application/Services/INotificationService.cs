using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Application.DTOs.Notifications;

namespace Citrine.Application.Services;

public interface INotificationService
{
    Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(int employeeId, bool isAdmin = false);
    Task<bool> SendNotificationAsync(SendNotificationRequest request, int senderId);
    Task<bool> MarkAsReadAsync(int notificationId, int employeeId);
}
