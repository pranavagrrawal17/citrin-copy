using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Mobile.Services;

public interface IApiService
{
    string AuthToken { get; set; }
    int UserId { get; set; }
    string UserEmail { get; set; }
    string UserRole { get; set; }
    string UserFullName { get; set; }

    Task<bool> LoginAsync(string email, string password);
    Task<bool> RestoreSessionAsync();
    Task<bool> RegisterAsync(RegisterRequest request);
    void Logout();
    Task<Dictionary<string, object>?> GetProfileAsync();
    Task<AttendanceRecordDto?> GetActiveAttendanceAsync();
    Task<AttendanceRecordDto?> CheckInAsync(double lat, double lon, string address, string selfieBase64, bool isMockLocation);
    Task<AttendanceRecordDto?> CheckOutAsync(double lat, double lon, string address, string selfieBase64, bool isMockLocation);
    Task<List<AttendanceRecordDto>> GetAttendanceHistoryAsync(DateTime start, DateTime end);
    Task<List<AttendanceRecordDto>> GetTodayAttendancesAsync();
    Task<EmployeeDurationStatsDto?> GetDurationStatsAsync();
    
    Task<List<LeaveRequestDto>> GetMyLeavesAsync();
    Task<List<LeaveRequestDto>> GetPendingLeavesAsync();
    Task<List<LeaveTypeDto>> GetLeaveTypesAsync();
    Task<LeaveRequestDto?> ApplyLeaveAsync(ApplyLeaveRequest request);
    Task<bool> ActionLeaveAsync(ApproveLeaveRequest request);
    Task<bool> CancelLeaveAsync(int id);

    Task<List<NotificationDto>> GetNotificationsAsync();
    Task<bool> MarkNotificationReadAsync(int notificationId);
    Task<bool> SendNotificationAsync(SendNotificationRequest request);

    Task<DashboardStatsDto?> GetAdminStatsAsync();
    Task<List<EmployeeDto>> GetEmployeesAsync();
    Task<bool> UpdateGeofenceAsync(UpdateGeofenceRequest request);
    Task<List<HolidayDto>> GetUpcomingHolidaysAsync();
    Task<List<RoleDto>> GetRolesAsync();
}
