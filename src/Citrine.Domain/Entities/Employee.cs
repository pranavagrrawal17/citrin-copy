using System;
using System.Collections.Generic;
using Citrine.Domain.Enums;

namespace Citrine.Domain.Entities;

public class Employee
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int Id { get => UsersRegistrationId; set => UsersRegistrationId = value; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? PasswordHash { get => Password; set => Password = value; }
    
    public string? Username { get; set; }
    public string? Password { get; set; } // Used for PasswordHash mapping
    public string? FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; } = string.Empty;
    public string? Email { get; set; } = string.Empty;
    
    // Application specific mappings
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public EmployeeRole Role { get; set; } = EmployeeRole.Employee;
    
    public int? BranchId { get; set; }
    public virtual Department? Department { get; set; }

    public WorkLocationType WorkLocation { get; set; } = WorkLocationType.InOffice;

    // Geofencing parameters for employee
    public double? GeofenceLatitude { get; set; }
    public double? GeofenceLongitude { get; set; }
    public double? GeofenceRadiusInMeters { get; set; }

    public string? ProfileImagePath { get; set; }
    public string? RfidCardId { get; set; }
    public bool IsActive { get; set; } = true;
    public string? DeviceId { get; set; }

    // Legacy tblUsersRegistration fields
    public string? EmployeeCode { get; set; }
    public string? OfficerFullName { get; set; }
    public int UsersRegistrationId { get; set; }

    public string? Designation { get; set; }
    public int? RoleId { get; set; }
    public virtual Role? RoleEntity { get; set; }
    public string? DepartmentName { get; set; }
    public string? SectionName { get; set; }
    public string? ManagerName { get; set; }
    public int? ManagerId { get; set; }
    public string? MobileNumber { get; set; }
    public string? Fax { get; set; }
    public string? BranchName { get; set; }
    public int? CompanyId { get; set; }
    public DateTime? DOJ { get; set; }
    public DateTime? DOB { get; set; }
    public string? address1 { get; set; }
    public string? address2 { get; set; }
    public string? MobileNumber2 { get; set; }
    public string? FatherName { get; set; }
    public string? MotherName { get; set; }
    public string? KeyResponsibilities { get; set; }

    // Audit columns in tblUsersRegistration
    public DateTime? CreatedDate { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public int? UpdatedBy { get; set; }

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

    public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public virtual ICollection<LocationLog> LocationLogs { get; set; } = new List<LocationLog>();
    public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public virtual ICollection<EmployeeLeaveBalance> LeaveBalances { get; set; } = new List<EmployeeLeaveBalance>();
}
