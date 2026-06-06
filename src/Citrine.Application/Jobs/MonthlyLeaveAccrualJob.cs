using System;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Domain.Interfaces;

namespace Citrine.Application.Jobs;

public class MonthlyLeaveAccrualJob
{
    private readonly IEmployeeRepository _employeeRepository;

    public MonthlyLeaveAccrualJob(IEmployeeRepository employeeRepository)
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
                if (casual != null) casual.RemainingLeaves += 1;
                
                var sick = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 2);
                if (sick != null) sick.RemainingLeaves += 1;
                
                await _employeeRepository.UpdateAsync(employee);
            }
        }

        Console.WriteLine($"[Hangfire] Ran Monthly Leave Accrual at {Citrine.Shared.Utils.TimeHelper.GetIstTime()}");
    }
}
