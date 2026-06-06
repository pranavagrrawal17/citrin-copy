using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Citrine.Maui.Services
{
    public interface IApiService
    {
        Task<string> LoginAsync(string email, string password);
        Task<List<EmployeeDto>> GetAllEmployeesAsync(string token);
        Task<bool> AddEmployeeAsync(EmployeeDto employee, string token);
        Task<bool> UpdateEmployeeAsync(EmployeeDto employee, string token);
        Task<bool> DeleteEmployeeAsync(int employeeId, string token);
        Task<List<LeaveTypeDto>> GetLeaveTypesAsync(string token);
        Task<bool> ApplyLeaveAsync(LeaveApplyDto request, string token);
        Task<List<LeaveRecordDto>> GetLeaveHistoryAsync(string token);
        Task<List<NotificationDto>> GetNotificationsAsync(string token);
        Task<ProfileDto> GetProfileAsync(string token);
        // Admin employee management
        Task<List<EmployeeDto>> GetAllEmployeesAsync(string token);
        Task<bool> AddEmployeeAsync(EmployeeDto employee, string token);
        Task<bool> UpdateEmployeeAsync(EmployeeDto employee, string token);
        Task<bool> DeleteEmployeeAsync(int employeeId, string token);
    }

    // Simple DTOs (could be moved to shared library)
    public class EmployeeDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string ProfileImagePath { get; set; }
        public int TotalLeaves { get; set; }
        public int UsedLeaves { get; set; }
        public int RemainingLeaves { get; set; }
        public int PendingRequests { get; set; }
    }

    public class LeaveTypeDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class LeaveApplyDto
    {
        public int EmployeeId { get; set; }
        public int LeaveTypeId { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public string Reason { get; set; }
        public string DocumentPath { get; set; }
    }

    public class LeaveRecordDto
    {
        public int Id { get; set; }
        public string LeaveType { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public string Status { get; set; }
    }

    public class NotificationDto
    {
        public int Id { get; set; }
        public string Message { get; set; }
        public string SentBy { get; set; }
        public string SentTo { get; set; }
        public string Timestamp { get; set; }
    }

    public class ProfileDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string ProfileImageUrl { get; set; }
    }
}
