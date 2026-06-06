using System;

namespace Citrine.Domain.Entities;

public class EmployeeLeaveBalance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int LeaveTypeId { get; set; }
    public int TotalLeaves { get; set; }
    public int UsedLeaves { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.DatabaseGenerated(System.ComponentModel.DataAnnotations.Schema.DatabaseGeneratedOption.Computed)]
    public int RemainingLeaves { get; set; }
    public DateTime? LastCreditDate { get; set; }
    public string? QuarterName { get; set; }
    public DateTime? ExpiryDate { get; set; }

    public virtual Employee? Employee { get; set; }
}
