using System;
using Citrine.Domain.Enums;

namespace Citrine.Domain.Entities;

public class LeaveRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int LeaveTypeId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? TotalDays { get; set; }
    public string? Reason { get; set; }
    public string? LeaveStatus { get; set; }
    public DateTime? AppliedDate { get; set; }
    public int? ApprovedBy { get; set; }
    public string? Remarks { get; set; }
    public string? ReasonOfLeave { get; set; }
    public string? Documents { get; set; }

    public virtual Employee? Employee { get; set; }
}
