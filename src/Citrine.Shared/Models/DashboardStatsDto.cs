using System.Collections.Generic;

namespace Citrine.Shared.Models;

public class DashboardStatsDto
{
    public int TotalEmployees { get; set; }
    public int PresentToday { get; set; }
    public int LateToday { get; set; }
    public int AbsentToday { get; set; }
    public int OnLeaveToday { get; set; }
    public int LiveTrackingCount { get; set; }

    public List<DepartmentStatsDto> DepartmentBreakdown { get; set; } = new();
    public List<MonthlyAttendanceStatsDto> MonthlyHistory { get; set; } = new();

    public List<string> EmployeesOnLeaveList { get; set; } = new();
}

public class DepartmentStatsDto
{
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int PresentCount { get; set; }
}

public class MonthlyAttendanceStatsDto
{
    public string MonthName { get; set; } = string.Empty; // e.g. "Jan", "Feb"
    public double PresentPercentage { get; set; }
    public double AbsentPercentage { get; set; }
}
