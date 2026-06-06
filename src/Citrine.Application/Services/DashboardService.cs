using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ILeaveRequestRepository _leaveRepository;
    private readonly ILocationLogRepository _locationRepository;
    private readonly IRepository<Department> _departmentRepository;

    public DashboardService(
        IEmployeeRepository employeeRepository,
        IAttendanceRepository attendanceRepository,
        ILeaveRequestRepository leaveRepository,
        ILocationLogRepository locationRepository,
        IRepository<Department> departmentRepository)
    {
        _employeeRepository = employeeRepository;
        _attendanceRepository = attendanceRepository;
        _leaveRepository = leaveRepository;
        _locationRepository = locationRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<DashboardStatsDto> GetAdminStatsAsync()
    {
        var employees = (await _employeeRepository.GetAllAsync()).ToList();
        var departments = (await _departmentRepository.GetAllAsync()).ToList();
        var todayRecords = (await _attendanceRepository.GetTodayRecordsAsync(Citrine.Shared.Utils.TimeHelper.GetIstTime())).ToList();
        var pendingLeaves = (await _leaveRepository.GetPendingLeavesAsync()).ToList();
        
        // In database, employees might not have Role populated since it's NotMapped. Check by RoleId instead.
        var isEmployee = (int? roleId) => roleId == null || (roleId != 1 && roleId != 3 && roleId != 4 && roleId != 2 && roleId != 1016);
        var totalEmployees = employees.Count(e => isEmployee(e.RoleId) && e.IsActive);
        
        var presentToday = todayRecords.Count(r => r.Status != AttendanceStatus.Absent);
        var lateToday = todayRecords.Count(r => r.Status == AttendanceStatus.Late);
        var absentToday = totalEmployees - presentToday;

        // Active leaves today
        var today = Citrine.Shared.Utils.TimeHelper.GetIstTime().Date;
        var activeLeaves = (await _leaveRepository.FindAsync(l => 
            l.LeaveStatus == "Approved" && 
            l.FromDate.HasValue && l.FromDate.Value.Date <= today && 
            l.ToDate.HasValue && l.ToDate.Value.Date >= today)).ToList();
        var onLeaveToday = activeLeaves.Select(l => l.EmployeeId).Distinct().Count();

        // Live tracking count (employees who reported location in the last 15 minutes)
        var fifteenMinsAgo = Citrine.Shared.Utils.TimeHelper.GetIstTime().AddMinutes(-15);
        var recentLogs = (await _locationRepository.FindAsync(l => l.RecordedAt >= fifteenMinsAgo)).ToList();
        var liveTrackingCount = recentLogs.Select(l => l.EmployeeId).Distinct().Count();

        // Department breakdown
        var departmentStats = new List<DepartmentStatsDto>();
        foreach (var dept in departments)
        {
            var deptEmployees = employees.Where(e => e.BranchId == dept.Id && isEmployee(e.RoleId)).ToList();
            var deptEmpIds = deptEmployees.Select(e => e.UsersRegistrationId).ToHashSet();
            var deptPresent = todayRecords.Count(r => deptEmpIds.Contains(r.EmployeeId));

            departmentStats.Add(new DepartmentStatsDto
            {
                DepartmentName = dept.BranchName ?? "Unknown",
                TotalEmployees = deptEmployees.Count,
                PresentCount = deptPresent
            });
        }

        // Mock monthly attendance statistics (standard visual helper for charts)
        var monthlyHistory = new List<MonthlyAttendanceStatsDto>
        {
            new() { MonthName = "Jan", PresentPercentage = 88, AbsentPercentage = 12 },
            new() { MonthName = "Feb", PresentPercentage = 90, AbsentPercentage = 10 },
            new() { MonthName = "Mar", PresentPercentage = 92, AbsentPercentage = 8 },
            new() { MonthName = "Apr", PresentPercentage = 85, AbsentPercentage = 15 },
            new() { MonthName = "May", PresentPercentage = 94, AbsentPercentage = 6 }
        };

        var onLeaveNames = activeLeaves
            .Select(l => employees.FirstOrDefault(e => e.UsersRegistrationId == l.EmployeeId))
            .Where(e => e != null)
            .Select(e => $"{e.FirstName} {e.LastName}")
            .ToList();

        return new DashboardStatsDto
        {
            TotalEmployees = totalEmployees,
            PresentToday = presentToday,
            LateToday = lateToday,
            AbsentToday = Math.Max(0, absentToday - onLeaveToday),
            OnLeaveToday = onLeaveToday,
            LiveTrackingCount = liveTrackingCount,
            DepartmentBreakdown = departmentStats,
            MonthlyHistory = monthlyHistory,
            EmployeesOnLeaveList = onLeaveNames
        };
    }
}
