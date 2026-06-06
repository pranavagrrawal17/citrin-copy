using System;
using Citrine.Domain.Enums;

namespace Citrine.Domain.Entities;

public class AttendanceRecord : BaseEntity
{
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;
    
    public string? EmployeeName { get; set; }
    public string? EmployeeEmail { get; set; }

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

    public AttendanceStatus Status { get; set; } = AttendanceStatus.OnTime;
    public string? DeviceInfo { get; set; }
    public bool IsFakeGpsDetected { get; set; }
    public bool IsAutoCheckout { get; set; }
    public double DistanceFromOfficeInMeters { get; set; }
}
