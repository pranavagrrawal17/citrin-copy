using System.Threading.Tasks;
using Citrine.Application.Services;
using Citrine.Domain.Interfaces;
using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;

namespace Citrine.API.Hubs;

public class FirebaseNotificationDispatcher : INotificationDispatcher
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILogger<FirebaseNotificationDispatcher> _logger;

    public FirebaseNotificationDispatcher(IEmployeeRepository employeeRepository, ILogger<FirebaseNotificationDispatcher> logger)
    {
        _employeeRepository = employeeRepository;
        _logger = logger;
    }

    public async Task DispatchToAllAsync(string title, string message)
    {
        try
        {
            var fcmMessage = new Message()
            {
                Topic = "all",
                Notification = new Notification()
                {
                    Title = title,
                    Body = message
                }
            };
            await FirebaseMessaging.DefaultInstance.SendAsync(fcmMessage);
            _logger.LogInformation("Sent FCM broadcast message.");
        }
        catch (System.Exception ex)
        {
            _logger.LogError(ex, "Failed to send FCM broadcast.");
        }
    }

    public async Task DispatchToUserAsync(int employeeId, string title, string message)
    {
        try
        {
            var employee = await _employeeRepository.GetByIdAsync(employeeId);
            if (employee != null && !string.IsNullOrEmpty(employee.DeviceId))
            {
                var fcmMessage = new Message()
                {
                    Token = employee.DeviceId,
                    Notification = new Notification()
                    {
                        Title = title,
                        Body = message
                    }
                };
                await FirebaseMessaging.DefaultInstance.SendAsync(fcmMessage);
                _logger.LogInformation($"Sent FCM message to employee {employeeId}");
            }
            else
            {
                _logger.LogWarning($"Employee {employeeId} has no DeviceId (FCM token) set.");
            }
        }
        catch (System.Exception ex)
        {
            _logger.LogError(ex, $"Failed to send FCM message to employee {employeeId}.");
        }
    }
}
