using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public interface IAttendanceService
{
    Task<AttendanceRecordDto?> CheckInAsync(int employeeId, CheckInRequest request);
    Task<AttendanceRecordDto?> CheckOutAsync(int employeeId, CheckOutRequest request);
    Task<AttendanceRecordDto?> GetActiveRecordAsync(int employeeId);
    Task<IEnumerable<AttendanceRecordDto>> GetHistoryAsync(int employeeId, DateTime start, DateTime end);
    Task<IEnumerable<AttendanceRecordDto>> GetTodayRecordsAsync(int currentUserId, string role);
    Task<EmployeeDurationStatsDto> GetEmployeeDurationStatsAsync(int employeeId);
}
