using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public interface ILeaveService
{
    Task<LeaveRequestDto?> ApplyLeaveAsync(int employeeId, ApplyLeaveRequest request);
    Task<LeaveRequestDto?> ApproveOrRejectLeaveAsync(int adminId, ApproveLeaveRequest request);
    Task<IEnumerable<LeaveRequestDto>> GetEmployeeLeavesAsync(int employeeId);
    Task<IEnumerable<LeaveRequestDto>> GetPendingLeavesAsync();
    Task<IEnumerable<LeaveRequestDto>> GetManagerPendingLeavesAsync(int managerId);
    Task<IEnumerable<LeaveRequestDto>> GetCalendarAsync(int year, int month);
    Task<IEnumerable<LeaveRequestDto>> GetAllLeavesAsync();
    Task<bool> CancelLeaveAsync(int employeeId, int leaveId);
    Task<IEnumerable<LeaveTypeDto>> GetLeaveTypesAsync();
}
