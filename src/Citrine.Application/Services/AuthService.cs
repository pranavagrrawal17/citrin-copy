using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public class AuthService : IAuthService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IRepository<Department> _departmentRepository;
    private readonly IConfiguration _configuration;

    public AuthService(
        IEmployeeRepository employeeRepository,
        IRepository<Department> departmentRepository,
        IConfiguration configuration)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _configuration = configuration;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        Console.WriteLine($"Login attempt - Email: '{request.Email}', Username: '{request.Username}', Password length: {request.Password?.Length}");
        var identifier = !string.IsNullOrWhiteSpace(request.Username) ? request.Username : request.Email;
        Console.WriteLine($"Resolved identifier: '{identifier}'");
        var employee = await _employeeRepository.GetByUsernameAsync(identifier);
        
        if (employee == null)
        {
            Console.WriteLine("Employee not found in DB.");
            return null;
        }
        
        if (!employee.IsActive)
        {
            Console.WriteLine("Employee account is disabled (inactive).");
            return null;
        }
        
        // Verify password (supports hashed and legacy plain passwords)
        if (!VerifyPassword(request.Password, employee.Password))
        {
            // Fallback to plain comparison for legacy entries
            if (employee.Password != request.Password)
            {
                Console.WriteLine($"Password mismatch. DB: '{employee.Password}', Request: '{request.Password}'");
                return null;
            }
        }
        
        Console.WriteLine("Login successful!");

        // Determine role: prioritize RoleId mapping if present; otherwise retain existing Role value.
        if (employee.RoleId.HasValue)
        {
            if (employee.RoleId == 3 || employee.RoleId == 1 || employee.RoleId == 4) employee.Role = EmployeeRole.Admin;
            else if (employee.RoleId == 2 || employee.RoleId == 1016) employee.Role = EmployeeRole.Manager;
            else employee.Role = EmployeeRole.Employee;
        }
        // If RoleId is null, keep the Role already set on the employee entity.
        

        if (request.DeviceId != null)
        {
            employee.DeviceId = request.DeviceId;
            await _employeeRepository.UpdateAsync(employee);
        }

        var token = GenerateJwtToken(employee);

        return new LoginResponse
        {
            Token = token,
            RefreshToken = Guid.NewGuid().ToString(), // Placeholder for refresh token flow
            Email = employee.Email ?? "",
            Role = employee.Role.ToString(),
            UserId = employee.UsersRegistrationId,
            FirstName = employee.FirstName ?? "",
            LastName = employee.LastName ?? ""
        };
    }

    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        if (await _employeeRepository.EmailExistsAsync(request.Email))
        {
            return false;
        }

        var employee = new Employee
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Password = request.Password, // Legacy sync stores plain password
            Role = Enum.TryParse<EmployeeRole>(request.Role, true, out var role) ? role : EmployeeRole.Employee,
            BranchId = request.DepartmentId,
            WorkLocation = (Citrine.Domain.Enums.WorkLocationType)request.WorkLocation,
            IsActive = true,

            // Legacy tblUsersRegistration fields
            Username = request.Username,
            EmployeeCode = request.EmployeeCode,
            OfficerFullName = request.OfficerFullName,
            Designation = request.Designation,
            RoleId = request.RoleId,
            DepartmentName = request.DepartmentName,
            SectionName = request.SectionName,
            ManagerName = request.ManagerName,
            ManagerId = request.ManagerId,
            MobileNumber = request.MobileNumber,
            Fax = request.Fax,
            BranchName = request.BranchName,
            CompanyId = request.CompanyId,
            DOJ = request.DOJ,
            DOB = request.DOB,
            address1 = request.Address1,
            address2 = request.Address2,
            MobileNumber2 = request.MobileNumber2,
            FatherName = request.FatherName,
            MotherName = request.MotherName,
            KeyResponsibilities = request.KeyResponsibilities,

            // Document Paths and Names
            AadhaarPath = request.AadhaarPath,
            AadhaarName = request.AadhaarName,
            PanPath = request.PanPath,
            PanName = request.PanName,
            ResumePath = request.ResumePath,
            ResumeName = request.ResumeName,
            TenthMarksheetPath = request.TenthMarksheetPath,
            TenthMarksheetName = request.TenthMarksheetName,
            TwelfthMarksheetPath = request.TwelfthMarksheetPath,
            TwelfthMarksheetName = request.TwelfthMarksheetName,
            GraduationMarksheetPath = request.GraduationMarksheetPath,
            GraduationMarksheetName = request.GraduationMarksheetName,
            AdditionalCertificatePath = request.AdditionalCertificatePath,
            AdditionalCertificateNames = request.AdditionalCertificateNames
        };

        await _employeeRepository.AddEmployeeWithLegacySyncAsync(employee, request.Password);
        return true;
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    private bool VerifyPassword(string password, string hashedPassword)
    {
        return HashPassword(password) == hashedPassword;
    }

    private string GenerateJwtToken(Employee employee)
    {
        var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"] ?? "SUPER_SECRET_KEY_FOR_CITRINE_ENTERPRISE_MAUI_12345");
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, employee.UsersRegistrationId.ToString()),
                new Claim(ClaimTypes.Email, employee.Email ?? ""),
                new Claim(ClaimTypes.Role, employee.Role.ToString()),
                new Claim("FirstName", employee.FirstName ?? ""),
                new Claim("LastName", employee.LastName ?? "")
            }),
            Expires = Citrine.Shared.Utils.TimeHelper.GetIstTime().AddDays(7),
            Issuer = _configuration["Jwt:Issuer"] ?? "CitrineAPI",
            Audience = _configuration["Jwt:Audience"] ?? "CitrineClient",
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public async Task<EmployeeDto> GetEmployeeProfileAsync(int employeeId)
    {
        var employee = await _employeeRepository.GetByIdAsync(employeeId);
        if (employee == null) return null;

        var department = employee.BranchId.HasValue 
            ? await _departmentRepository.GetByIdAsync(employee.BranchId.Value) 
            : null;

        return new EmployeeDto
        {
            Id = employee.UsersRegistrationId,
            FirstName = employee.FirstName ?? "",
            LastName = employee.LastName ?? "",
            Email = employee.Email ?? "",
            Role = employee.Role.ToString(),
            DepartmentName = department?.BranchName ?? employee.DepartmentName ?? "Unassigned",
            DepartmentId = employee.BranchId,
            IsActive = employee.IsActive,
            ProfileImagePath = employee.ProfileImagePath,
            Designation = employee.Designation,
            MobileNumber = employee.MobileNumber,
            GeofenceLatitude = employee.GeofenceLatitude,
            GeofenceLongitude = employee.GeofenceLongitude,
            GeofenceRadiusInMeters = employee.GeofenceRadiusInMeters,
            DateJoined = employee.DOJ,
            EmployeeCode = employee.EmployeeCode,
            ManagerName = employee.ManagerName
        };
    }
}
