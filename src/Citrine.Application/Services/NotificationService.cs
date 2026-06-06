using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Application.DTOs.Notifications;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;

namespace Citrine.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly Microsoft.Extensions.Configuration.IConfiguration _config;
    private readonly INotificationDispatcher _dispatcher;

    public NotificationService(
        INotificationRepository notificationRepository, 
        IEmployeeRepository employeeRepository, 
        Microsoft.Extensions.Configuration.IConfiguration config,
        INotificationDispatcher dispatcher)
    {
        _notificationRepository = notificationRepository;
        _employeeRepository = employeeRepository;
        _config = config;
        _dispatcher = dispatcher;
    }

    public async Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(int employeeId, bool isAdmin = false)
    {
        var notifications = await _notificationRepository.GetAllAsync();
        
        List<Notification> userNotifs;
        if (isAdmin)
        {
            var allNotifs = notifications.Where(n => !n.IsDeleted).ToList();
            var personalNotifs = allNotifs.Where(n => n.Type != "Broadcast" && n.Type != "AnnouncementRead" && n.EmployeeId == employeeId).ToList();
            var broadcastNotifs = allNotifs.Where(n => n.Type == "Broadcast").ToList();
            
            // Group broadcasts and prefer the current user's copy so they can mark it as read
            var uniqueBroadcastNotifs = broadcastNotifs
                .GroupBy(n => new { n.Title, n.Message, n.CreatedBy, n.CreatedAt })
                .Select(g => g.FirstOrDefault(n => n.EmployeeId == employeeId) ?? g.First())
                .ToList();
                
            userNotifs = personalNotifs.Concat(uniqueBroadcastNotifs).ToList();
        }
        else
        {
            userNotifs = notifications.Where(n => n.EmployeeId == employeeId && !n.IsDeleted && n.Type != "AnnouncementRead").ToList();
        }
        
        var employees = await _employeeRepository.GetAllAsync();
        var employeeDict = employees.ToDictionary(e => e.UsersRegistrationId.ToString(), e => $"{e.FirstName} {e.LastName}".Trim());

        var result = userNotifs
            .Select(n => {
                var senderName = "System";
                if (!string.IsNullOrEmpty(n.CreatedBy) && employeeDict.TryGetValue(n.CreatedBy, out var name))
                {
                    senderName = name;
                }
                var recipientName = "System";
                if (employeeDict.TryGetValue(n.EmployeeId.ToString(), out var recName))
                {
                    recipientName = recName;
                }
                return new NotificationDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    Type = n.Type,
                    CreatedAt = n.CreatedAt,
                    SenderName = senderName,
                    RecipientName = recipientName
                };
            }).ToList();

        // Fetch read announcements for this user
        var readAnnouncementIds = notifications
            .Where(n => n.EmployeeId == employeeId && n.Type == "AnnouncementRead")
            .Select(n => n.Title)
            .ToHashSet();

        // Fetch tblAnnouncements
        var connStr = _config.GetSection("ConnectionStrings")["DefaultConnection"];
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new Microsoft.Data.SqlClient.SqlConnection(connStr);
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT AnnouncementId, Title, CreatedDate FROM tblAnnouncements WHERE IsActive = 1 ORDER BY CreatedDate DESC";
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    var annId = reader.GetInt32(0);
                    var title = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    var created = reader.IsDBNull(2) ? DateTime.Now : reader.GetDateTime(2);
                    var isRead = readAnnouncementIds.Contains(annId.ToString());

                    result.Add(new NotificationDto
                    {
                        Id = -annId, // Negative ID for announcements
                        Title = "Announcement",
                        Message = title,
                        IsRead = isRead,
                        Type = "Broadcast",
                        CreatedAt = created,
                        SenderName = "Admin",
                        RecipientName = "All"
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading announcements: {ex.Message}");
            }
        }

        return result.OrderByDescending(n => n.CreatedAt).ToList();
    }

    public async Task<bool> SendNotificationAsync(SendNotificationRequest request, int senderId)
    {
        if (request.EmployeeId.HasValue)
        {
            var notification = new Notification
            {
                EmployeeId = request.EmployeeId.Value,
                Title = request.Title,
                Message = request.Message,
                Type = "Personal",
                IsRead = false,
                CreatedAt = Citrine.Shared.Utils.TimeHelper.GetIstTime(),
                CreatedBy = senderId.ToString()
            };
            await _notificationRepository.AddAsync(notification);
            
            // Try sending push notification
            await _dispatcher.DispatchToUserAsync(request.EmployeeId.Value, request.Title, request.Message);
        }
        else
        {
            var allEmployees = await _employeeRepository.GetAllAsync();
            var now = Citrine.Shared.Utils.TimeHelper.GetIstTime();
            foreach (var emp in allEmployees)
            {
                var notification = new Notification
                {
                    EmployeeId = emp.UsersRegistrationId,
                    Title = request.Title,
                    Message = request.Message,
                    Type = "Broadcast",
                    IsRead = false,
                    CreatedAt = now,
                    CreatedBy = senderId.ToString()
                };
                await _notificationRepository.AddAsync(notification);
                
            }
                
            // Try sending push notification
            await _dispatcher.DispatchToAllAsync(request.Title, request.Message);
        }

        return true;
    }

    public async Task<bool> MarkAsReadAsync(int notificationId, int employeeId)
    {
        if (notificationId < 0)
        {
            var announcementId = Math.Abs(notificationId).ToString();
            var notifications = await _notificationRepository.GetAllAsync();
            var existing = notifications.FirstOrDefault(n => n.EmployeeId == employeeId && n.Type == "AnnouncementRead" && n.Title == announcementId);
            if (existing == null)
            {
                await _notificationRepository.AddAsync(new Notification
                {
                    EmployeeId = employeeId,
                    Title = announcementId,
                    Message = "Read",
                    Type = "AnnouncementRead",
                    IsRead = true,
                    CreatedAt = Citrine.Shared.Utils.TimeHelper.GetIstTime(),
                    CreatedBy = employeeId.ToString()
                });
            }
            return true;
        }

        var notification = await _notificationRepository.GetByIdAsync(notificationId);
        if (notification != null && notification.EmployeeId == employeeId)
        {
            notification.IsRead = true;
            notification.ModifiedAt = Citrine.Shared.Utils.TimeHelper.GetIstTime();
            await _notificationRepository.UpdateAsync(notification);
            return true;
        }
        return false;
    }
}
