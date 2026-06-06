using System;

namespace Citrine.Shared.Models
{
    public class EmployeeDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}";
        public string Email { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string Role { get; set; } = string.Empty;
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? ManagerId { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? ProfileImagePath { get; set; }
        public string? Designation { get; set; }
        public string? MobileNumber { get; set; }
        public bool IsActive { get; set; }

        public double? GeofenceLatitude { get; set; }
        public double? GeofenceLongitude { get; set; }
        public double? GeofenceRadiusInMeters { get; set; }
        public string? DeviceId { get; set; }
        public string? RfidCardId { get; set; }
        public DateTime? DateJoined { get; set; }
        public string? EmployeeCode { get; set; }
        public string? ManagerName { get; set; }
        
        public string Experience {
            get {
                if (!DateJoined.HasValue) return "Newbie";
                
                var joinDate = DateJoined.Value;
                var now = DateTime.Now;
                var totalMonths = ((now.Year - joinDate.Year) * 12) + now.Month - joinDate.Month;
                if (now.Day < joinDate.Day) {
                    totalMonths--;
                }
                
                if (totalMonths < 0) return "Newbie";
                if (totalMonths == 0) return "Started this month";
                
                var years = totalMonths / 12;
                var months = totalMonths % 12;
                
                if (years > 0 && months > 0) return $"{years}y {months}m";
                if (years > 0) return $"{years}y";
                return $"{months}m";
            }
        }
    }

    public class DepartmentDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
    }

    public class UpdateGeofenceRequest
    {
        public int EmployeeId { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double RadiusInMeters { get; set; }
    }
}
