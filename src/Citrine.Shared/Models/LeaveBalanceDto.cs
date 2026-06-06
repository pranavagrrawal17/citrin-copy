using System;

namespace Citrine.Shared.Models;

public class LeaveBalanceDto
{
    public string LeaveTypeName { get; set; } = string.Empty;
    public int TotalLeaves { get; set; }
    public int UsedLeaves { get; set; }
    public int RemainingLeaves { get; set; }
    public int PendingRequests { get; set; }
}
