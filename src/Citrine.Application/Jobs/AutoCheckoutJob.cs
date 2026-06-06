using System;
using System.Threading.Tasks;
using Citrine.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Citrine.Application.Jobs;

public class AutoCheckoutJob
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ILogger<AutoCheckoutJob> _logger;

    public AutoCheckoutJob(IAttendanceRepository attendanceRepository, ILogger<AutoCheckoutJob> logger)
    {
        _attendanceRepository = attendanceRepository;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        _logger.LogInformation("Starting AutoCheckoutJob at {Time}", Citrine.Shared.Utils.TimeHelper.GetIstTime());

        var timeNow = Citrine.Shared.Utils.TimeHelper.GetIstTime();
        var activeRecords = await _attendanceRepository.GetTodayRecordsAsync(timeNow);
        
        int count = 0;
        foreach (var record in activeRecords)
        {
            if (record.CheckOutTime == null)
            {
                record.CheckOutTime = timeNow;
                record.IsAutoCheckout = true;
                record.CheckOutAddress = "System Auto-Checkout";
                await _attendanceRepository.UpdateAsync(record);
                count++;
            }
        }

        _logger.LogInformation("AutoCheckoutJob completed. Auto-checked out {Count} employees.", count);
    }
}
