using System;

namespace Citrine.Shared.Models;

public class ApplyLeaveRequest
{
    public string LeaveType { get; set; } = string.Empty; // SickLeave, CasualLeave, PaidLeave, WorkFromHome
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? AttachmentPath { get; set; }
}

public class ApproveLeaveRequest
{
    public int LeaveRequestId { get; set; }
    public bool Approve { get; set; }
    public string? RejectionReason { get; set; }
}

public class LeaveRequestDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Pending, Approved, Rejected
    public string? ActionedBy { get; set; }
    public string? RejectionReason { get; set; }
    public string? AttachmentPath { get; set; }
}

public class LeaveTypeDto
{
    public int Id { get; set; }
    public string LeaveName { get; set; } = string.Empty;
    public int DefaultDays { get; set; }
}
