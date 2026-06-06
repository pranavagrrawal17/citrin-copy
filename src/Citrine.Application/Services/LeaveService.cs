using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public class LeaveService : ILeaveService
{
    private readonly ILeaveRequestRepository _leaveRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IConfiguration _config;

    public LeaveService(
        ILeaveRequestRepository leaveRepository,
        IEmployeeRepository employeeRepository,
        IConfiguration config)
    {
        _leaveRepository = leaveRepository;
        _employeeRepository = employeeRepository;
        _config = config;
    }

    public async Task<LeaveRequestDto?> ApplyLeaveAsync(int employeeId, ApplyLeaveRequest request)
    {
        if (request.StartDate > request.EndDate)
        {
            throw new ArgumentException("Start date cannot be after end date.");
        }

        var employee = await _employeeRepository.GetByIdWithBalanceAsync(employeeId);
        if (employee == null) return null;

        // Check Overlaps
        var existingLeaves = await _leaveRepository.GetEmployeeLeavesAsync(employeeId);
        var hasOverlap = existingLeaves.Any(l => 
            l.LeaveStatus != "Rejected" && 
            request.StartDate <= l.ToDate && request.EndDate >= l.FromDate);
        
        if (hasOverlap)
        {
            throw new InvalidOperationException("Leave request dates overlap with an existing leave.");
        }

        // Calculate business days
        int workingDays = CalculateWorkingDays(request.StartDate, request.EndDate);
        if (workingDays <= 0)
        {
            throw new InvalidOperationException("Leave duration must include at least one working day.");
        }

        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();
        int leaveTypeId = 1; // Default to Casual Leave (1)
        if (int.TryParse(request.LeaveType, out var parsedId))
        {
            leaveTypeId = parsedId;
        }
        else
        {
            // Normalize request and map names ignoring spaces and case
            var normalizedRequest = request.LeaveType.Replace(" ", "", StringComparison.OrdinalIgnoreCase);
            var match = leaveTypeMap.FirstOrDefault(x =>
                x.Value.Replace(" ", "", StringComparison.OrdinalIgnoreCase)
                .Equals(normalizedRequest, StringComparison.OrdinalIgnoreCase));
            if (match.Value != null)
            {
                leaveTypeId = match.Key;
            }
        }
        
        // Generic balance validation for any leave type with a balance record
        var balanceRow = employee.LeaveBalances?.FirstOrDefault(b => b.LeaveTypeId == leaveTypeId);
        var totalLeavesAllowed = balanceRow?.TotalLeaves ?? 0;

        // Sum of all approved/pending leaves for this type
        var usedLeavesSoFar = existingLeaves
            .Where(l => l.LeaveTypeId == leaveTypeId && (l.LeaveStatus == "Approved" || l.LeaveStatus == "Pending"))
            .Sum(l => l.TotalDays ?? CalculateWorkingDays(l.FromDate ?? DateTime.Today, l.ToDate ?? DateTime.Today));

        // Only validate balance for Casual Leave (LeaveTypeId = 1)
        if (leaveTypeId == 1) 
        {
            if (totalLeavesAllowed - usedLeavesSoFar < workingDays)
                throw new InvalidOperationException($"Insufficient leave balance. You only have {Math.Max(0, totalLeavesAllowed - usedLeavesSoFar)} remaining casual leaves.");
        }

        if (balanceRow != null)
        {
            // Deduct used leaves for this leave type (legacy sync)
            balanceRow.UsedLeaves += workingDays;
            await _employeeRepository.UpdateAsync(employee);
        }

        var leave = new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveTypeId = leaveTypeId,
            FromDate = request.StartDate,
            ToDate = request.EndDate,
            TotalDays = workingDays,
            Reason = request.Reason,
            ReasonOfLeave = request.Reason, // mapped to legacy
            LeaveStatus = "Pending",
            AppliedDate = Citrine.Shared.Utils.TimeHelper.GetIstTime(),
            Documents = request.AttachmentPath
        };

        await _leaveRepository.AddAsync(leave);
        leave.Employee = employee;

        return MapToDto(leave, leaveTypeMap);
    }

    private int CalculateWorkingDays(DateTime start, DateTime end)
    {
        // Sandwich policy: all calendar days in the date range are counted as leave days, 
        // including Sundays. Saturday is a regular working day.
        return (int)(end.Date - start.Date).TotalDays + 1;
    }

    public async Task<LeaveRequestDto?> ApproveOrRejectLeaveAsync(int adminId, ApproveLeaveRequest request)
    {
        var leave = await _leaveRepository.GetByIdAsync(request.LeaveRequestId);
        if (leave == null) return null;

        var admin = await _employeeRepository.GetByIdAsync(adminId);
        if (admin == null) throw new UnauthorizedAccessException();

        if (admin.RoleId != 3 && admin.RoleId != 1 && admin.RoleId != 4 && admin.RoleId != 2 && admin.RoleId != 1016) // 3,1,4=Admin, 2,1016=Manager
            throw new UnauthorizedAccessException("Only Admin or Manager can approve leaves.");

        // If the actioner is a Manager, check if they are the manager of the employee
        if (admin.RoleId == 2 || admin.RoleId == 1016)
        {
            var employee = await _employeeRepository.GetByIdAsync(leave.EmployeeId);
            if (employee == null)
                throw new InvalidOperationException("Employee not found.");

            bool isManager = employee.ManagerId == adminId || 
                             (!string.IsNullOrEmpty(employee.ManagerName) && 
                              employee.ManagerName.Equals($"{admin.FirstName} {admin.LastName}", StringComparison.OrdinalIgnoreCase));
            
            if (!isManager)
                throw new UnauthorizedAccessException("You are not authorized to action leaves for this employee.");
        }

        if (!request.Approve)
        {
            leave.LeaveStatus = "Rejected";
            leave.Remarks = request.RejectionReason;
            leave.ApprovedBy = adminId;

            // Restore balance upon rejection for the specific leave type, if a balance record exists
            var employee = await _employeeRepository.GetByIdWithBalanceAsync(leave.EmployeeId);
            var balanceRow = employee?.LeaveBalances?.FirstOrDefault(b => b.LeaveTypeId == leave.LeaveTypeId);
            if (balanceRow != null)
            {
                int workingDays = leave.TotalDays ?? CalculateWorkingDays(leave.FromDate ?? DateTime.Today, leave.ToDate ?? DateTime.Today);
                balanceRow.UsedLeaves -= workingDays;
                await _employeeRepository.UpdateAsync(employee);
            }
        }
        else
        {
            leave.LeaveStatus = "Approved";
            leave.ApprovedBy = adminId;
            
            // Note: Balance is already deducted when the leave is applied, so no need to deduct here.
        }

        await _leaveRepository.UpdateAsync(leave);

        var empForDto = await _employeeRepository.GetByIdAsync(leave.EmployeeId);
        if (empForDto != null) leave.Employee = empForDto;

        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();
        var dto = MapToDto(leave, leaveTypeMap);
        dto.ActionedBy = $"{admin.FirstName} {admin.LastName}";
        return dto;
    }

    public async Task<bool> CancelLeaveAsync(int employeeId, int leaveId)
    {
        var leave = await _leaveRepository.GetByIdAsync(leaveId);
        if (leave == null) return false;

        if (leave.EmployeeId != employeeId) return false;

        if (leave.LeaveStatus != "Pending")
            return false; // Only allow cancelling pending leaves

        // Restore Balance for the specific leave type
        var employee = await _employeeRepository.GetByIdWithBalanceAsync(leave.EmployeeId);
        var balanceRow = employee?.LeaveBalances?.FirstOrDefault(b => b.LeaveTypeId == leave.LeaveTypeId);

        if (balanceRow != null)
        {
            int workingDays = leave.TotalDays ?? CalculateWorkingDays(leave.FromDate ?? DateTime.Today, leave.ToDate ?? DateTime.Today);
            // RemainingLeaves is a computed column in the DB, so we only update UsedLeaves
            balanceRow.UsedLeaves -= workingDays;

            await _employeeRepository.UpdateAsync(employee);
        }

        await _leaveRepository.DeleteAsync(leave);
        return true;
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetEmployeeLeavesAsync(int employeeId)
    {
        var leaves = await _leaveRepository.GetEmployeeLeavesAsync(employeeId);
        var allEmployees = await _employeeRepository.GetAllAsync();
        var empDict = allEmployees.ToDictionary(e => e.UsersRegistrationId, e => $"{e.FirstName} {e.LastName}");
        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();

        return leaves.Select(l => {
            var dto = MapToDto(l, leaveTypeMap);
            if (l.ApprovedBy.HasValue && empDict.TryGetValue(l.ApprovedBy.Value, out var actionerName))
            {
                dto.ActionedBy = actionerName;
            }
            return dto;
        });
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetPendingLeavesAsync()
    {
        var leaves = await _leaveRepository.GetPendingLeavesAsync();
        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();
        return leaves.Select(l => MapToDto(l, leaveTypeMap));
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetManagerPendingLeavesAsync(int managerId)
    {
        var manager = await _employeeRepository.GetByIdAsync(managerId);
        if (manager == null) return new List<LeaveRequestDto>();

        var managerName = $"{manager.FirstName} {manager.LastName}";
        var leaves = await _leaveRepository.GetPendingLeavesForManagerAsync(managerId, managerName);
        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();
        return leaves.Select(l => MapToDto(l, leaveTypeMap));
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetCalendarAsync(int year, int month)
    {
        var startOfMonth = new DateTime(year, month, 1);
        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

        var leaves = await _leaveRepository.FindAsync(l => 
            l.LeaveStatus == "Approved" && 
            l.FromDate <= endOfMonth && l.ToDate >= startOfMonth);

        foreach (var leave in leaves)
        {
            if (leave.Employee == null)
            {
                leave.Employee = await _employeeRepository.GetByIdAsync(leave.EmployeeId);
            }
        }

        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();
        return leaves.Select(l => MapToDto(l, leaveTypeMap));
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetAllLeavesAsync()
    {
        var leaves = await _leaveRepository.GetAllLeavesAsync();
        var allEmployees = await _employeeRepository.GetAllAsync();
        var empDict = allEmployees.ToDictionary(e => e.UsersRegistrationId, e => $"{e.FirstName} {e.LastName}");
        var leaveTypeMap = await GetLeaveTypeNamesMapAsync();

        return leaves.Select(l => {
            var dto = MapToDto(l, leaveTypeMap);
            if (l.ApprovedBy.HasValue && empDict.TryGetValue(l.ApprovedBy.Value, out var approverName))
            {
                dto.ActionedBy = approverName;
            }
            return dto;
        });
    }

    private LeaveRequestDto MapToDto(LeaveRequest leave, Dictionary<int, string> leaveTypeMap)
    {
        var leaveTypeName = leaveTypeMap.TryGetValue(leave.LeaveTypeId, out var name) ? name : leave.LeaveTypeId.ToString();

        return new LeaveRequestDto
        {
            Id = leave.Id,
            EmployeeId = leave.EmployeeId,
            EmployeeName = leave.Employee != null ? $"{leave.Employee.FirstName} {leave.Employee.LastName}" : "Unknown Employee",
            DepartmentName = leave.Employee?.DepartmentName ?? "General",
            LeaveType = leaveTypeName,
            StartDate = leave.FromDate ?? DateTime.Today,
            EndDate = leave.ToDate ?? DateTime.Today,
            Reason = leave.Reason ?? leave.ReasonOfLeave ?? "",
            Status = leave.LeaveStatus ?? "Unknown",
            RejectionReason = leave.Remarks,
            ActionedBy = leave.ApprovedBy?.ToString(),
            AttachmentPath = leave.Documents
        };
    }

    public async Task<IEnumerable<LeaveTypeDto>> GetLeaveTypesAsync()
    {
        var leaveTypes = new List<LeaveTypeDto>();
        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT Id, LeaveName, DefaultDays FROM tblLeaveTypes";
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    leaveTypes.Add(new LeaveTypeDto
                    {
                        Id = reader.GetInt32(0),
                        LeaveName = reader.GetString(1),
                        DefaultDays = reader.IsDBNull(2) ? 0 : reader.GetInt32(2)
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching leave types: {ex.Message}");
            }
        }

        if (leaveTypes.Count == 0)
        {
            // Fallback default leave types
            leaveTypes.Add(new LeaveTypeDto { Id = 1, LeaveName = "Casual Leave", DefaultDays = 12 });
            leaveTypes.Add(new LeaveTypeDto { Id = 2, LeaveName = "Sick Leave", DefaultDays = 12 });
            leaveTypes.Add(new LeaveTypeDto { Id = 3, LeaveName = "Leave Without Pay", DefaultDays = 0 });
            leaveTypes.Add(new LeaveTypeDto { Id = 8, LeaveName = "Work From Home", DefaultDays = 24 });
        }

        return leaveTypes;
    }

    private async Task<Dictionary<int, string>> GetLeaveTypeNamesMapAsync()
    {
        var map = new Dictionary<int, string>();
        try
        {
            var types = await GetLeaveTypesAsync();
            foreach (var t in types)
            {
                map[t.Id] = t.LeaveName;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error mapping leave types: {ex.Message}");
        }
        return map;
    }
}
