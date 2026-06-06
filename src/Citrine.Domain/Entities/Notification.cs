using System;

namespace Citrine.Domain.Entities;

public class Notification : BaseEntity
{
    public int EmployeeId { get; set; }


    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? Type { get; set; } // Reminder, LateAlert, GeofenceViolation, LeaveResponse
}
