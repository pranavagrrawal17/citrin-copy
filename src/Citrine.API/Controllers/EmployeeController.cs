using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;

using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Citrine.API.Controllers;

[Authorize]
public class EmployeeController : BaseApiController
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IRepository<Department> _departmentRepository;
    private readonly IConfiguration _config;

    public EmployeeController(
        IEmployeeRepository employeeRepository,
        IRepository<Department> departmentRepository,
        IConfiguration config)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _config = config;
    }

    [HttpGet("roles")]
    [AllowAnonymous]
    public async Task<IActionResult> GetRoles()
    {
        var roles = new List<object>();
        try
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
            await conn.OpenAsync();
            using var cmd = new SqlCommand("SELECT Id, RoleName FROM tblRoles WHERE IsActive = 1", conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                roles.Add(new { Id = reader.GetInt32(0), RoleName = reader.GetString(1) });
            }
            return Ok(roles);
        }
        catch (Exception ex)
        {
            // fallback to Roles if tblRoles doesn't exist
            try 
            {
                using var conn2 = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                await conn2.OpenAsync();
                using var cmd2 = new SqlCommand("SELECT Id, RoleName FROM Roles", conn2);
                using var reader2 = await cmd2.ExecuteReaderAsync();
                while (await reader2.ReadAsync())
                {
                    roles.Add(new { Id = reader2.GetInt32(0), RoleName = reader2.GetString(1) });
                }
                return Ok(roles);
            }
            catch (Exception)
            {
                return Ok(new[] { new { Id = 1, RoleName = "Admin" }, new { Id = 2, RoleName = "Manager" }, new { Id = 3, RoleName = "Employee" } });
            }
        }
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetProfile()
    {
        var employee = await _employeeRepository.GetByIdWithBalanceAsync(CurrentUserId);
        if (employee == null)
            return NotFound(new { message = "Employee not found." });

        var profile = new Dictionary<string, object>
        {
            ["Id"] = employee.UsersRegistrationId,
            ["FirstName"] = employee.FirstName ?? "Unknown",
            ["LastName"] = employee.LastName ?? "",
            ["Email"] = employee.Email,
            ["Role"] = (employee.RoleId == 3 || employee.RoleId == 1 || employee.RoleId == 4) ? "Admin" : (employee.RoleId == 2 || employee.RoleId == 1016) ? "Manager" : "Employee",
            ["DepartmentName"] = employee.Department?.BranchName ?? employee.DepartmentName ?? "General",
            ["ProfilePictureUrl"] = "",
            ["IsActive"] = employee.IsActive,
            ["GeofenceLatitude"] = employee.GeofenceLatitude ?? 23.1794,
            ["GeofenceLongitude"] = employee.GeofenceLongitude ?? 77.4553,
            ["GeofenceRadiusInMeters"] = employee.GeofenceRadiusInMeters ?? 0,
            ["DeviceId"] = employee.DeviceId ?? "",
            ["RfidCardId"] = employee.RfidCardId ?? ""
        };

        if (employee.LeaveBalances != null && employee.LeaveBalances.Any())
        {
            profile["CasualLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 1)?.RemainingLeaves ?? 0;
            profile["SickLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 2)?.RemainingLeaves ?? 0;
            profile["AnnualLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 3)?.RemainingLeaves ?? 0;
        }

        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM tblUsersRegistration WHERE UsersRegistrationId = @id";
                command.Parameters.AddWithValue("@id", employee.UsersRegistrationId);
                
                using var reader = await command.ExecuteReaderAsync();
                int? sqlEmployeeId = null;
                if (await reader.ReadAsync())
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var colName = reader.GetName(i);
                        if (!reader.IsDBNull(i))
                        {
                            if (colName.Equals("DepartmentId", StringComparison.OrdinalIgnoreCase) ||
                                colName.Equals("RoleId", StringComparison.OrdinalIgnoreCase) ||
                                colName.Equals("ManagerId", StringComparison.OrdinalIgnoreCase) ||
                                colName.Equals("CompanyId", StringComparison.OrdinalIgnoreCase) ||
                                colName.Equals("BranchId", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            var val = reader.GetValue(i);
                            profile[colName] = val;
                            if (colName.Equals("Id", StringComparison.OrdinalIgnoreCase) && val is int idVal)
                            {
                                sqlEmployeeId = idVal;
                            }
                            else if (colName.Equals("UsersRegistrationId", StringComparison.OrdinalIgnoreCase) && val is int urId)
                            {
                                sqlEmployeeId = urId;
                            }
                        }
                    }
                }
                reader.Close();

                if (sqlEmployeeId.HasValue)
                {
                    using var cmd2 = connection.CreateCommand();
                    cmd2.CommandText = @"
                        SELECT 
                            ISNULL((SELECT SUM(TotalLeaves) FROM tblLeaveBalance WHERE EmployeeId = @empId AND LeaveTypeId = 1), 0) as TotalLeaves,
                            ISNULL((SELECT SUM(TotalDays) FROM tblLeaves WHERE EmployeeId = @empId AND (LeaveStatus = 'Approved' OR LeaveStatus = 'Pending') AND LeaveTypeId = 1), 0) as UsedLeaves
                    ";
                    cmd2.Parameters.AddWithValue("@empId", sqlEmployeeId.Value);
                    using var r2 = await cmd2.ExecuteReaderAsync();
                    
                    profile["TotalLeaves"] = 0;
                    profile["UsedLeaves"] = 0;
                    profile["RemainingLeaves"] = 0;

                    if (await r2.ReadAsync())
                    {
                        var total = r2.GetInt32(0);
                        var used = r2.GetInt32(1);
                        profile["TotalLeaves"] = total;
                        profile["UsedLeaves"] = used;
                        profile["RemainingLeaves"] = Math.Max(0, total - used);
                    }
                    r2.Close();

                    // Query for Pending Requests
                    using var cmd3 = connection.CreateCommand();
                    cmd3.CommandText = @"
                        SELECT COUNT(*) 
                        FROM tblLeaves 
                        WHERE EmployeeId = @guidId AND (LeaveStatus = 'Pending')";
                    cmd3.Parameters.AddWithValue("@guidId", CurrentUserId);
                    var pendingCount = await cmd3.ExecuteScalarAsync();
                    profile["PendingRequests"] = pendingCount != null ? Convert.ToInt32(pendingCount) : 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching remote attributes: {ex.Message}");
            }
        }

        return Ok(profile);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll()
    {
        var allEmployees = await _employeeRepository.GetAllAsync();
        var employees = allEmployees.Where(e => e.IsActive).ToList();
        
        bool isManagerOrAdmin = User.IsInRole("Admin") || User.IsInRole("Manager");

        var dtoList = employees.Select(e => {
            bool isSelf = e.UsersRegistrationId == CurrentUserId;
            bool canViewFull = isManagerOrAdmin || isSelf;

            return new EmployeeDto
            {
                Id = e.UsersRegistrationId,
                FirstName = e.FirstName ?? "Unknown",
                LastName = e.LastName ?? "",
                Email = e.Email,
                Username = canViewFull ? e.Username : null,
                Role = (e.RoleId == 3 || e.RoleId == 1 || e.RoleId == 4) ? "Admin" : (e.RoleId == 2 || e.RoleId == 1016) ? "Manager" : "Employee",
                DepartmentId = e.BranchId,
                DepartmentName = e.Department?.BranchName ?? e.DepartmentName ?? "General",
                ProfilePictureUrl = "",
                IsActive = e.IsActive,
                GeofenceLatitude = canViewFull ? (e.GeofenceLatitude ?? 23.1794) : null,
                GeofenceLongitude = canViewFull ? (e.GeofenceLongitude ?? 77.4553) : null,
                GeofenceRadiusInMeters = canViewFull ? e.GeofenceRadiusInMeters : null,
                RfidCardId = canViewFull ? e.RfidCardId : null,
                Designation = e.Designation,
                MobileNumber = e.MobileNumber,
                DateJoined = e.DOJ ?? e.CreatedDate,
                EmployeeCode = e.EmployeeCode,
                ManagerName = e.ManagerName
            };
        }).ToList();

        // Enrich with ProfileImagePath from company DB
        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                // Build lookups from raw DB for maximum accuracy
                var profileImagePaths = new Dictionary<int, string>();
                var rawEmails = new Dictionary<int, string>();
                var rawDepartments = new Dictionary<int, string>();

                using var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    SELECT u.UsersRegistrationId, u.Email, b.BranchName, u.ProfileImagePath 
                    FROM tblUsersRegistration u
                    LEFT JOIN tblBranches b ON u.BranchId = b.Id";
                
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    int id = reader.GetInt32(0);
                    
                    var email = reader.IsDBNull(1) ? null : reader.GetString(1);
                    if (!string.IsNullOrEmpty(email)) rawEmails[id] = email;

                    var dept = reader.IsDBNull(2) ? null : reader.GetString(2);
                    if (!string.IsNullOrEmpty(dept)) rawDepartments[id] = dept;

                    var path = reader.IsDBNull(3) ? null : reader.GetString(3);
                    if (!string.IsNullOrEmpty(path)) profileImagePaths[id] = path;
                }
                reader.Close();

                foreach (var dto in dtoList)
                {
                    if (profileImagePaths.TryGetValue(dto.Id, out var imgPath))
                        dto.ProfileImagePath = imgPath;
                    
                    if (rawEmails.TryGetValue(dto.Id, out var exactEmail))
                        dto.Email = exactEmail;
                        
                    if (rawDepartments.TryGetValue(dto.Id, out var exactDept))
                        dto.DepartmentName = exactDept;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching ProfileImagePath from company DB: {ex.Message}");
            }
        }

        return Ok(dtoList);
    }

    [HttpPost("geofence")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateGeofence([FromBody] UpdateGeofenceRequest request)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId);
        if (employee == null)
            return NotFound(new { message = "Employee not found." });

        employee.GeofenceLatitude = request.Latitude;
        employee.GeofenceLongitude = request.Longitude;
        employee.GeofenceRadiusInMeters = request.RadiusInMeters;

        await _employeeRepository.UpdateAsync(employee);

        return Ok(new { message = "Geofence updated successfully." });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetEmployeeById(int id)
    {
        var employee = await _employeeRepository.GetByIdWithBalanceAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found." });

        bool isSelf = id == CurrentUserId;
        bool isManagerOrAdmin = employee.ManagerId == CurrentUserId;
        // Or if the current user role is Admin
        if (User.IsInRole("Admin") || User.IsInRole("Manager")) 
        {
            // Note: In a real app we might verify if the manager is actually THEIR manager, but we'll allow Manager/Admin full access for now.
            isManagerOrAdmin = true; 
        }

        var profile = new Dictionary<string, object>
        {
            ["Id"] = employee.UsersRegistrationId,
            ["id"] = employee.UsersRegistrationId,
            ["Email"] = employee.Email ?? "",
            ["email"] = employee.Email ?? "",
            ["DepartmentName"] = employee.Department?.BranchName ?? employee.DepartmentName ?? "General",
            ["departmentName"] = employee.Department?.BranchName ?? employee.DepartmentName ?? "General",
            ["Designation"] = employee.Designation ?? "",
            ["designation"] = employee.Designation ?? "",
            ["phoneNumber"] = employee.MobileNumber ?? "",
            ["phone"] = employee.MobileNumber ?? "",
            ["MobileNumber"] = employee.MobileNumber ?? "",
            ["IsActive"] = employee.IsActive,
            ["isActive"] = employee.IsActive,
            ["FirstName"] = employee.FirstName ?? "Unknown",
            ["firstName"] = employee.FirstName ?? "Unknown",
            ["LastName"] = employee.LastName ?? "",
            ["lastName"] = employee.LastName ?? ""
        };

        // If the user is fetching their own profile, or if an admin/manager is fetching it, we provide the full data.
        if (isSelf || isManagerOrAdmin)
        {
            profile["FirstName"] = employee.FirstName ?? "Unknown";
            profile["firstName"] = employee.FirstName ?? "Unknown";
            profile["LastName"] = employee.LastName ?? "";
            profile["lastName"] = employee.LastName ?? "";
            profile["Role"] = (employee.RoleId == 3 || employee.RoleId == 1 || employee.RoleId == 4) ? "Admin" : (employee.RoleId == 2 || employee.RoleId == 1016) ? "Manager" : "Employee";
            profile["role"] = profile["Role"];
            profile["ProfilePictureUrl"] = "";
            profile["profilePictureUrl"] = "";
            profile["GeofenceLatitude"] = employee.GeofenceLatitude ?? 23.1794;
            profile["GeofenceLongitude"] = employee.GeofenceLongitude ?? 77.4553;
            profile["GeofenceRadiusInMeters"] = employee.GeofenceRadiusInMeters ?? 0;
            profile["DeviceId"] = employee.DeviceId ?? "";
            profile["RfidCardId"] = employee.RfidCardId ?? "";
            profile["dateJoined"] = employee.DOJ ?? employee.CreatedDate;
            profile["joinedDate"] = employee.DOJ ?? employee.CreatedDate;

            if (employee.LeaveBalances != null && employee.LeaveBalances.Any())
            {
                profile["CasualLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 1)?.RemainingLeaves ?? 0;
                profile["SickLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 2)?.RemainingLeaves ?? 0;
                profile["AnnualLeavesRemaining"] = employee.LeaveBalances.FirstOrDefault(b => b.LeaveTypeId == 3)?.RemainingLeaves ?? 0;
            }

            var connStr = _config.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrEmpty(connStr))
            {
                try
                {
                    using var connection = new SqlConnection(connStr);
                    await connection.OpenAsync();
                    using var command = connection.CreateCommand();
                    command.CommandText = "SELECT * FROM tblUsersRegistration WHERE UsersRegistrationId = @id";
                    command.Parameters.AddWithValue("@id", employee.UsersRegistrationId);
                    
                    using var reader = await command.ExecuteReaderAsync();
                    int? sqlEmployeeId = null;
                    if (await reader.ReadAsync())
                    {
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            var colName = reader.GetName(i);
                            if (!reader.IsDBNull(i))
                            {
                                if (colName.Equals("DepartmentId", StringComparison.OrdinalIgnoreCase) ||
                                    colName.Equals("RoleId", StringComparison.OrdinalIgnoreCase) ||
                                    colName.Equals("ManagerId", StringComparison.OrdinalIgnoreCase) ||
                                    colName.Equals("CompanyId", StringComparison.OrdinalIgnoreCase) ||
                                    colName.Equals("BranchId", StringComparison.OrdinalIgnoreCase))
                                {
                                    continue;
                                }

                                var val = reader.GetValue(i);
                                profile[colName] = val;
                                
                                // Map to camelCase for the frontend modal compatibility
                                if (!string.IsNullOrEmpty(colName))
                                {
                                    var camelColName = char.ToLower(colName[0]) + colName.Substring(1);
                                    profile[camelColName] = val;
                                }

                                if (colName.Equals("Id", StringComparison.OrdinalIgnoreCase) && val is int idVal)
                                {
                                    sqlEmployeeId = idVal;
                                }
                                else if (colName.Equals("UsersRegistrationId", StringComparison.OrdinalIgnoreCase) && val is int urId)
                                {
                                    sqlEmployeeId = urId;
                                }
                            }
                        }
                    }
                    reader.Close();

                    if (sqlEmployeeId.HasValue)
                    {
                        using var cmd2 = connection.CreateCommand();
                        cmd2.CommandText = @"
                            SELECT 
                                ISNULL((SELECT SUM(TotalLeaves) FROM tblLeaveBalance WHERE EmployeeId = @empId AND LeaveTypeId = 1), 0) as TotalLeaves,
                                ISNULL((SELECT SUM(TotalDays) FROM tblLeaves WHERE EmployeeId = @empId AND (LeaveStatus = 'Approved' OR LeaveStatus = 'Pending') AND LeaveTypeId = 1), 0) as UsedLeaves
                        ";
                        cmd2.Parameters.AddWithValue("@empId", sqlEmployeeId.Value);
                        using var r2 = await cmd2.ExecuteReaderAsync();
                        
                        profile["TotalLeaves"] = 0;
                        profile["totalLeaves"] = 0;
                        profile["UsedLeaves"] = 0;
                        profile["usedLeaves"] = 0;
                        profile["RemainingLeaves"] = 0;
                        profile["remainingLeaves"] = 0;

                        if (await r2.ReadAsync())
                        {
                            var total = r2.GetInt32(0);
                            var used = r2.GetInt32(1);
                            var rem = Math.Max(0, total - used);

                            profile["TotalLeaves"] = total;
                            profile["totalLeaves"] = total;
                            profile["UsedLeaves"] = used;
                            profile["usedLeaves"] = used;
                            profile["RemainingLeaves"] = rem;
                            profile["remainingLeaves"] = rem;
                        }
                        r2.Close();

                        // Query for Pending Requests
                        using var cmd3 = connection.CreateCommand();
                        cmd3.CommandText = @"
                            SELECT COUNT(*) 
                            FROM tblLeaves 
                            WHERE EmployeeId = @guidId AND (LeaveStatus = 'Pending')";
                        cmd3.Parameters.AddWithValue("@guidId", employee.UsersRegistrationId);
                        var pendingCount = await cmd3.ExecuteScalarAsync();
                        var pCount = pendingCount != null ? Convert.ToInt32(pendingCount) : 0;
                        profile["PendingRequests"] = pCount;
                        profile["pendingRequests"] = pCount;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error fetching remote attributes for employee {id}: {ex.Message}");
                }
            }
        }

        return Ok(profile);
    }

    [HttpGet("rfid/{rfidTag}")]
    [AllowAnonymous] // Assuming scanner might not be logged in or we secure it differently
    public async Task<IActionResult> GetByRfid(string rfidTag)
    {
        var employee = await _employeeRepository.GetByRfidAsync(rfidTag);
        if (employee == null)
            return NotFound(new { message = "RFID tag not recognized." });

        return Ok(new EmployeeDto
        {
            Id = employee.UsersRegistrationId,
            FirstName = employee.FirstName ?? "Unknown",
            LastName = employee.LastName,
            Email = employee.Email,
            Role = (employee.RoleId == 3 || employee.RoleId == 1 || employee.RoleId == 4) ? "Admin" : (employee.RoleId == 2 || employee.RoleId == 1016) ? "Manager" : "Employee",
            DepartmentId = employee.BranchId,
            DepartmentName = employee.RoleEntity?.RoleName ?? employee.DepartmentName ?? "General",
            ProfilePictureUrl = "",
            IsActive = employee.IsActive,
            GeofenceLatitude = employee.GeofenceLatitude ?? 23.1794,
            GeofenceLongitude = employee.GeofenceLongitude ?? 77.4553,
            GeofenceRadiusInMeters = employee.GeofenceRadiusInMeters,
            RfidCardId = employee.RfidCardId,
            Designation = employee.Designation,
            MobileNumber = employee.MobileNumber,
            EmployeeCode = employee.EmployeeCode,
            ManagerName = employee.ManagerName
        });
    }

    [HttpGet("team")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetTeam()
    {
        var manager = await _employeeRepository.GetByIdAsync(CurrentUserId);
        if (manager == null) return NotFound(new { message = "Manager not found." });

        var managerName = $"{manager.FirstName} {manager.LastName}";
        
        var allEmployees = await _employeeRepository.GetAllAsync();
        var team = allEmployees.Where(e => e.IsActive && (e.ManagerId == manager.UsersRegistrationId || e.ManagerName == managerName)).Select(e => new EmployeeDto
        {
            Id = e.UsersRegistrationId,
            FirstName = e.FirstName ?? "Unknown",
            LastName = e.LastName ?? "",
            Email = e.Email,
            Role = (e.RoleId == 3 || e.RoleId == 1 || e.RoleId == 4) ? "Admin" : (e.RoleId == 2 || e.RoleId == 1016) ? "Manager" : "Employee",
            DepartmentId = e.BranchId,
            DepartmentName = e.Department?.BranchName ?? e.DepartmentName ?? "General",
            ProfilePictureUrl = "",
            IsActive = e.IsActive,
            GeofenceLatitude = e.GeofenceLatitude ?? 23.1794,
            GeofenceLongitude = e.GeofenceLongitude ?? 77.4553,
            GeofenceRadiusInMeters = e.GeofenceRadiusInMeters,
            RfidCardId = e.RfidCardId,
            Designation = e.Designation,
            MobileNumber = e.MobileNumber,
            DateJoined = e.DOJ ?? e.CreatedDate,
            EmployeeCode = e.EmployeeCode,
            ManagerName = e.ManagerName
        }).ToList();

        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();

                var profileImagePaths = new Dictionary<int, string>();
                var rawEmails = new Dictionary<int, string>();
                var rawDepartments = new Dictionary<int, string>();

                using var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    SELECT u.UsersRegistrationId, u.Email, b.BranchName, u.ProfileImagePath 
                    FROM tblUsersRegistration u
                    LEFT JOIN tblBranches b ON u.BranchId = b.Id";
                
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    int id = reader.GetInt32(0);
                    
                    var email = reader.IsDBNull(1) ? null : reader.GetString(1);
                    if (!string.IsNullOrEmpty(email)) rawEmails[id] = email;

                    var dept = reader.IsDBNull(2) ? null : reader.GetString(2);
                    if (!string.IsNullOrEmpty(dept)) rawDepartments[id] = dept;

                    var path = reader.IsDBNull(3) ? null : reader.GetString(3);
                    if (!string.IsNullOrEmpty(path)) profileImagePaths[id] = path;
                }
                reader.Close();

                foreach (var dto in team)
                {
                    if (profileImagePaths.TryGetValue(dto.Id, out var imgPath))
                        dto.ProfileImagePath = imgPath;
                    
                    if (rawEmails.TryGetValue(dto.Id, out var exactEmail))
                        dto.Email = exactEmail;
                        
                    if (rawDepartments.TryGetValue(dto.Id, out var exactDept))
                        dto.DepartmentName = exactDept;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching from DB in GetTeam: {ex.Message}");
            }
        }

        return Ok(team);
    }

    [HttpGet("departments")]
    [AllowAnonymous]
    public async Task<IActionResult> GetDepartments()
    {
        var departments = await _departmentRepository.GetAllAsync();
        var dtos = departments.Select(d => new DepartmentDto
        {
            Id = d.Id,
            Name = d.BranchName ?? "Unknown",
            Code = d.UcsNo ?? "",
            EmployeeCount = d.Employees?.Count ?? 0 // Handled by EF Core includes
        });
        return Ok(dtos);
    }

    [HttpGet("branches")]
    [AllowAnonymous]
    public async Task<IActionResult> GetBranches()
    {
        var branches = new System.Collections.Generic.List<object>();
        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(connStr))
        {
            try
            {
                using var connection = new SqlConnection(connStr);
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT Id, BranchName FROM tblBranches ORDER BY BranchName";
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    branches.Add(new
                    {
                        id = reader.GetInt32(0),
                        branchName = reader.IsDBNull(1) ? "" : reader.GetString(1)
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching branches: {ex.Message}");
            }
        }
        return Ok(branches);
    }
}

