using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Domain.Entities;

namespace Citrine.Domain.Interfaces;

public interface ILeaveRequestRepository : IRepository<LeaveRequest>
{
    Task<IEnumerable<LeaveRequest>> GetEmployeeLeavesAsync(int employeeId);
    Task<IEnumerable<LeaveRequest>> GetPendingLeavesAsync();
    Task<IEnumerable<LeaveRequest>> GetPendingLeavesForManagerAsync(int managerId, string managerName);
    Task<IEnumerable<LeaveRequest>> GetAllLeavesAsync();
}
