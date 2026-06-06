using System;

namespace Citrine.Shared.Models;

public class LoginRequest
{
    public string? Email { get; set; }
    public string? Username { get; set; }
    public string Password { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Employee"; // Employee or Admin
    public int? DepartmentId { get; set; }
    public int WorkLocation { get; set; } = 0;

    // Legacy tblUsersRegistration fields
    public string? EmployeeCode { get; set; }
    public string? OfficerFullName { get; set; }
    public string? Designation { get; set; }
    public int? RoleId { get; set; }
    public string? DepartmentName { get; set; }
    public string? SectionName { get; set; }
    public string? ManagerName { get; set; }
    public int? ManagerId { get; set; }
    public string? MobileNumber { get; set; }
    public string? Fax { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public int? CompanyId { get; set; }
    public DateTime? DOJ { get; set; }
    public DateTime? DOB { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? MobileNumber2 { get; set; }
    public string? FatherName { get; set; }
    public string? MotherName { get; set; }
    public string? KeyResponsibilities { get; set; }

    // Document Paths and Names
    public string? AadhaarPath { get; set; }
    public string? AadhaarName { get; set; }
    public string? PanPath { get; set; }
    public string? PanName { get; set; }
    public string? ResumePath { get; set; }
    public string? ResumeName { get; set; }
    public string? TenthMarksheetPath { get; set; }
    public string? TenthMarksheetName { get; set; }
    public string? TwelfthMarksheetPath { get; set; }
    public string? TwelfthMarksheetName { get; set; }
    public string? GraduationMarksheetPath { get; set; }
    public string? GraduationMarksheetName { get; set; }
    public string? AdditionalCertificatePath { get; set; }
    public string? AdditionalCertificateNames { get; set; }
}

public class RoleDto
{
    public int Id { get; set; }
    public string RoleName { get; set; } = string.Empty;
}

public class RegisterDeviceRequest
{
    public required string Token { get; set; }
}
