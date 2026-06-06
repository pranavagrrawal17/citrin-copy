using System;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Domain.Interfaces;

namespace Citrine.Application.Jobs;

public class QuarterlyLeaveResetJob
{
    private readonly IEmployeeRepository _employeeRepository;

    public QuarterlyLeaveResetJob(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task RunAsync()
    {
        var employees = await _employeeRepository.GetAllWithBalancesAsync();
        foreach (var employee in employees)
        {
            if (employee.LeaveBalances != null && employee.LeaveBalances.Any())
            {
                var casual = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 1);
                if (casual != null) casual.RemainingLeaves = 0;
                
                var sick = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 2);
                if (sick != null) sick.RemainingLeaves = 0;
                
                await _employeeRepository.UpdateAsync(employee);
            }
        }

        Console.WriteLine($"[Hangfire] Ran Quarterly Leave Reset at {Citrine.Shared.Utils.TimeHelper.GetIstTime()}");
    }
}
