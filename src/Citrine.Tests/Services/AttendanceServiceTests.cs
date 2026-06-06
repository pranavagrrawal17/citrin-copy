using Xunit;
using Moq;
using Citrine.Application.Services;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;
using Citrine.Shared.Utils;
using System;
using System.Threading.Tasks;
using System.Linq.Expressions;
using System.Collections.Generic;

namespace Citrine.Tests.Services;

public class AttendanceServiceTests
{
    private readonly Mock<IAttendanceRepository> _attendanceRepositoryMock;
    private readonly Mock<IEmployeeRepository> _employeeRepositoryMock;
    private readonly AttendanceService _attendanceService;

    public AttendanceServiceTests()
    {
        _attendanceRepositoryMock = new Mock<IAttendanceRepository>();
        _employeeRepositoryMock = new Mock<IEmployeeRepository>();

        _attendanceService = new AttendanceService(
            _attendanceRepositoryMock.Object,
            _employeeRepositoryMock.Object);
    }

    [Fact]
    public async Task CheckInAsync_ShouldThrowException_WhenMockLocationDetected()
    {
        // Arrange
        var employeeId = 1;
        var request = new CheckInRequest 
        { 
            Latitude = 23.17961,
            Longitude = 77.45519,
            IsMockLocation = true 
        };
        var employee = new Employee { Id = employeeId, FirstName = "John", LastName = "Doe" };

        _employeeRepositoryMock.Setup(r => r.GetByIdAsync(employeeId))
            .ReturnsAsync(employee);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _attendanceService.CheckInAsync(employeeId, request));
        
        Assert.Equal("Fake GPS / Mock Location detected. Check-in rejected.", ex.Message);
        _attendanceRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>()), Times.Never);
    }

    [Fact]
    public async Task CheckInAsync_ShouldSucceed_WhenWithinGeofence()
    {
        // Arrange
        var employeeId = 1;
        var request = new CheckInRequest
        {
            Latitude = 23.17961, // Exact office location
            Longitude = 77.45519,
            Address = "Office Bhopal",
            IsMockLocation = false,
            DeviceInfo = "Android Phone"
        };
        var employee = new Employee
        {
            Id = employeeId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john@citrine.com",
            GeofenceLatitude = 23.17961,
            GeofenceLongitude = 77.45519,
            GeofenceRadiusInMeters = 100 // 100 meters
        };

        _employeeRepositoryMock.Setup(r => r.GetByIdAsync(employeeId))
            .ReturnsAsync(employee);
        _attendanceRepositoryMock.Setup(r => r.GetActiveRecordAsync(employeeId, It.IsAny<DateTime>()))
            .ReturnsAsync((AttendanceRecord?)null);

        // Act
        var result = await _attendanceService.CheckInAsync(employeeId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(employeeId, result.EmployeeId);
        Assert.Equal("John Doe", result.EmployeeName);
        _attendanceRepositoryMock.Verify(r => r.AddAsync(It.Is<AttendanceRecord>(rec => 
            rec.EmployeeId == employeeId && 
            rec.CheckInLatitude == request.Latitude && 
            rec.CheckInLongitude == request.Longitude && 
            rec.DistanceFromOfficeInMeters < 5.0 // Should be very close to 0
        )), Times.Once);
    }

    [Fact]
    public async Task CheckInAsync_ShouldThrowException_WhenOutsideGeofence()
    {
        // Arrange
        var employeeId = 1;
        var request = new CheckInRequest
        {
            Latitude = 28.6139, // Delhi (far from Bhopal)
            Longitude = 77.2090,
            IsMockLocation = false
        };
        var employee = new Employee
        {
            Id = employeeId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john@citrine.com",
            GeofenceLatitude = 23.17961, // Bhopal
            GeofenceLongitude = 77.45519,
            GeofenceRadiusInMeters = 1000 // 1 km
        };

        _employeeRepositoryMock.Setup(r => r.GetByIdAsync(employeeId))
            .ReturnsAsync(employee);
        _attendanceRepositoryMock.Setup(r => r.GetActiveRecordAsync(employeeId, It.IsAny<DateTime>()))
            .ReturnsAsync((AttendanceRecord?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _attendanceService.CheckInAsync(employeeId, request));
        
        Assert.Contains("outside the allowed office geofence radius", ex.Message);
        _attendanceRepositoryMock.Verify(r => r.AddAsync(It.IsAny<AttendanceRecord>()), Times.Never);
    }

    [Fact]
    public async Task CheckOutAsync_ShouldThrowException_WhenNoActiveCheckIn()
    {
        // Arrange
        var employeeId = 1;
        var request = new CheckOutRequest
        {
            Latitude = 23.17961,
            Longitude = 77.45519,
            IsMockLocation = false
        };

        _attendanceRepositoryMock.Setup(r => r.GetActiveRecordAsync(employeeId, It.IsAny<DateTime>()))
            .ReturnsAsync((AttendanceRecord?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _attendanceService.CheckOutAsync(employeeId, request));
        
        Assert.Equal("You must check-in before checking-out.", ex.Message);
    }

    [Fact]
    public async Task CheckOutAsync_ShouldSetHalfDay_WhenDurationIsLessThanFourHours()
    {
        // Arrange
        var employeeId = 1;
        var request = new CheckOutRequest
        {
            Latitude = 23.17961,
            Longitude = 77.45519,
            IsMockLocation = false
        };
        var employee = new Employee { Id = employeeId, FirstName = "John", LastName = "Doe" };
        var activeRecord = new AttendanceRecord
        {
            EmployeeId = employeeId,
            CheckInTime = TimeHelper.GetIstTime().AddHours(-3), // Checked in 3 hours ago
            CheckInLatitude = 23.17961,
            CheckInLongitude = 77.45519,
            Status = AttendanceStatus.OnTime
        };

        _employeeRepositoryMock.Setup(r => r.GetByIdAsync(employeeId))
            .ReturnsAsync(employee);
        _attendanceRepositoryMock.Setup(r => r.GetActiveRecordAsync(employeeId, It.IsAny<DateTime>()))
            .ReturnsAsync(activeRecord);

        // Act
        var result = await _attendanceService.CheckOutAsync(employeeId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("HalfDay", result.Status);
        _attendanceRepositoryMock.Verify(r => r.UpdateAsync(It.Is<AttendanceRecord>(rec => 
            rec.Status == AttendanceStatus.HalfDay && 
            rec.CheckOutTime.HasValue
        )), Times.Once);
    }
}
