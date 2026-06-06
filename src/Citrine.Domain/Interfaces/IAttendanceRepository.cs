using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Domain.Entities;

namespace Citrine.Domain.Interfaces;

public interface IAttendanceRepository : IRepository<AttendanceRecord>
{
    Task<AttendanceRecord?> GetActiveRecordAsync(int employeeId, DateTime date);
    Task<IEnumerable<AttendanceRecord>> GetEmployeeHistoryAsync(int employeeId, DateTime startDate, DateTime endDate);
    Task<IEnumerable<AttendanceRecord>> GetTodayRecordsAsync(DateTime date);
}
