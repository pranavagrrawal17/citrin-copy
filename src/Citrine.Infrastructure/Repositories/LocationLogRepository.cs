using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Infrastructure.Data;

namespace Citrine.Infrastructure.Repositories;

public class LocationLogRepository : Repository<LocationLog>, ILocationLogRepository
{
    public LocationLogRepository(CitrineDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<LocationLog>> GetRouteHistoryAsync(int employeeId, DateTime start, DateTime end)
    {
        return await _context.LocationLogs
            .Where(l => l.EmployeeId == employeeId && l.RecordedAt >= start && l.RecordedAt <= end)
            .OrderBy(l => l.RecordedAt)
            .ToListAsync();
    }

    public async Task<LocationLog?> GetLatestLocationAsync(int employeeId)
    {
        return await _context.LocationLogs
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.RecordedAt)
            .FirstOrDefaultAsync();
    }
}
