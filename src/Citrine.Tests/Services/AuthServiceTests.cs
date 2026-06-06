using Xunit;
using Moq;
using Citrine.Application.Services;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;

namespace Citrine.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IEmployeeRepository> _employeeRepositoryMock;
    private readonly Mock<IRepository<Department>> _departmentRepositoryMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _employeeRepositoryMock = new Mock<IEmployeeRepository>();
        _departmentRepositoryMock = new Mock<IRepository<Department>>();
        _configurationMock = new Mock<IConfiguration>();

        // Set up default configuration mock values
        _configurationMock.Setup(c => c["Jwt:Key"]).Returns("SUPER_SECRET_KEY_FOR_CITRINE_ENTERPRISE_MAUI_12345");
        _configurationMock.Setup(c => c["Jwt:Issuer"]).Returns("CitrineAPI");
        _configurationMock.Setup(c => c["Jwt:Audience"]).Returns("CitrineClient");

        _authService = new AuthService(
            _employeeRepositoryMock.Object,
            _departmentRepositoryMock.Object,
            _configurationMock.Object);
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenEmployeeNotFound()
    {
        // Arrange
        var request = new LoginRequest { Email = "nonexistent@citrine.com", Password = "password" };
        _employeeRepositoryMock.Setup(r => r.GetByUsernameAsync(request.Email))
            .ReturnsAsync((Employee?)null);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnNull_WhenPasswordIsIncorrect()
    {
        // Arrange
        var request = new LoginRequest { Email = "test@citrine.com", Password = "wrongpassword" };
        var employee = new Employee
        {
            Email = "test@citrine.com",
            PasswordHash = HashPassword("correctpassword")
        };
        _employeeRepositoryMock.Setup(r => r.GetByUsernameAsync(request.Email))
            .ReturnsAsync(employee);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_ShouldUpdateDeviceId_WhenDeviceIdIsProvided()
    {
        // Arrange
        var request = new LoginRequest 
        { 
            Email = "test@citrine.com", 
            Password = "correctpassword", 
            DeviceId = "new-device-id" 
        };
        var employee = new Employee
        {
            UsersRegistrationId = 1,
            FirstName = "Test",
            LastName = "User",
            Email = "test@citrine.com",
            PasswordHash = HashPassword("correctpassword"),
            Role = EmployeeRole.Employee
        };

        _employeeRepositoryMock.Setup(r => r.GetByUsernameAsync(request.Email))
            .ReturnsAsync(employee);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("new-device-id", employee.DeviceId);
        _employeeRepositoryMock.Verify(r => r.UpdateAsync(employee), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnValidResponse_OnSuccessfulLogin()
    {
        // Arrange
        var request = new LoginRequest { Email = "test@citrine.com", Password = "correctpassword" };
        var employeeId = Guid.NewGuid();
        var employee = new Employee
        {
            UsersRegistrationId = 2,
            FirstName = "Alice",
            LastName = "Smith",
            Email = "test@citrine.com",
            PasswordHash = HashPassword("correctpassword"),
            Role = EmployeeRole.Admin
        };

        _employeeRepositoryMock.Setup(r => r.GetByUsernameAsync(request.Email))
            .ReturnsAsync(employee);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(employee.Email, result.Email);
        Assert.Equal("Admin", result.Role);
        Assert.Equal(employee.FirstName, result.FirstName);
        Assert.Equal(employee.LastName, result.LastName);
        Assert.Equal(employee.UsersRegistrationId, result.UserId);
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task RegisterAsync_ShouldReturnFalse_WhenEmailAlreadyExists()
    {
        // Arrange
        var request = new RegisterRequest { Email = "existing@citrine.com", Password = "password" };
        _employeeRepositoryMock.Setup(r => r.EmailExistsAsync(request.Email))
            .ReturnsAsync(true);

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        Assert.False(result);
        _employeeRepositoryMock.Verify(r => r.AddEmployeeWithLegacySyncAsync(It.IsAny<Employee>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_ShouldCreateEmployee_WhenEmailDoesNotExist()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "new@citrine.com",
            Password = "password123",
            FirstName = "Bob",
            LastName = "Jones",
            Role = "Employee",
            EmployeeCode = "E002"
        };
        _employeeRepositoryMock.Setup(r => r.EmailExistsAsync(request.Email))
            .ReturnsAsync(false);

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        Assert.True(result);
        _employeeRepositoryMock.Verify(r => r.AddEmployeeWithLegacySyncAsync(
            It.Is<Employee>(e =>
                e.Email == request.Email &&
                e.FirstName == request.FirstName &&
                e.LastName == request.LastName &&
                e.EmployeeCode == request.EmployeeCode &&
                e.Role == EmployeeRole.Employee
            ),
            request.Password), Times.Once);
    }
}
