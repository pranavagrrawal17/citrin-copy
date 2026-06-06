using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Infrastructure.Data;

namespace Citrine.Infrastructure.Repositories;

public class AttendanceRepository : Repository<AttendanceRecord>, IAttendanceRepository
{
    public AttendanceRepository(CitrineDbContext context) : base(context)
    {
    }

    public async Task<AttendanceRecord?> GetActiveRecordAsync(int employeeId, DateTime date)
    {
        var localDate = date.Date;
        return await _context.AttendanceRecords
            .FirstOrDefaultAsync(r => r.EmployeeId == employeeId && r.CheckInTime.Date == localDate && r.CheckOutTime == null);
    }

    public async Task<IEnumerable<AttendanceRecord>> GetEmployeeHistoryAsync(int employeeId, DateTime startDate, DateTime endDate)
    {
        return await _context.AttendanceRecords
            .Where(r => r.EmployeeId == employeeId && r.CheckInTime >= startDate && r.CheckInTime <= endDate)
            .OrderByDescending(r => r.CheckInTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<AttendanceRecord>> GetTodayRecordsAsync(DateTime date)
    {
        var localDate = date.Date;
        return await _context.AttendanceRecords
            .Include(r => r.Employee)
            .ThenInclude(e => e.Department)
            .Where(r => r.CheckInTime.Date == localDate)
            .ToListAsync();
    }
}
