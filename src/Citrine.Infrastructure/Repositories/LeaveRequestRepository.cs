using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Infrastructure.Data;

namespace Citrine.Infrastructure.Repositories;

public class LeaveRequestRepository : Repository<LeaveRequest>, ILeaveRequestRepository
{
    public LeaveRequestRepository(CitrineDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<LeaveRequest>> GetEmployeeLeavesAsync(int employeeId)
    {
        return await _context.LeaveRequests
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.FromDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<LeaveRequest>> GetPendingLeavesAsync()
    {
        return await _context.LeaveRequests
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Where(l => l.LeaveStatus == "Pending")
            .OrderByDescending(l => l.AppliedDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<LeaveRequest>> GetPendingLeavesForManagerAsync(int managerId, string managerName)
    {
        return await _context.LeaveRequests
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Where(l => l.LeaveStatus == "Pending" && (l.Employee.ManagerId == managerId || l.Employee.ManagerName == managerName))
            .OrderByDescending(l => l.AppliedDate)
            .ToListAsync();
    }
    public async Task<IEnumerable<LeaveRequest>> GetAllLeavesAsync()
    {
        return await _context.LeaveRequests
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .OrderByDescending(l => l.AppliedDate)
            .ToListAsync();
    }
}
