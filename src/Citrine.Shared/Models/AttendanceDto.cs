using System;

namespace Citrine.Shared.Models;

public class CheckInRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Address { get; set; }
    public string? SelfieBase64 { get; set; }
    public string? DeviceInfo { get; set; }
    public bool IsMockLocation { get; set; }
}

public class CheckOutRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Address { get; set; }
    public string? SelfieBase64 { get; set; }
    public bool IsMockLocation { get; set; }
}

public class AttendanceRecordDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public double CheckInLatitude { get; set; }
    public double CheckInLongitude { get; set; }
    public double? CheckOutLatitude { get; set; }
    public double? CheckOutLongitude { get; set; }
    public string? CheckInAddress { get; set; }
    public string? CheckOutAddress { get; set; }
    public string? CheckInSelfieUrl { get; set; }
    public string? CheckOutSelfieUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DeviceInfo { get; set; }
    public bool IsFakeGpsDetected { get; set; }
    public double DistanceFromOfficeInMeters { get; set; }
    public string CoordinatesDisplay => $"Lat: {CheckInLatitude}, Lon: {CheckInLongitude}";
    public string? DailyTotalTime { get; set; }
}
