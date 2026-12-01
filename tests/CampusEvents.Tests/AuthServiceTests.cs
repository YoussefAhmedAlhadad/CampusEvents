using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace CampusEvents.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IRoleRepository> _roleRepositoryMock = new();
    private readonly PasswordHasher<User> _passwordHasher = new();

    private AuthService CreateService() =>
        new(_userRepositoryMock.Object, _roleRepositoryMock.Object, _passwordHasher);

    [Fact]
    public async Task RegisterAsync_WithValidUniqueEmail_CreatesStudentUserAndHashesPassword()
    {
        var studentRole = new Role { Id = 3, Name = RoleNames.Student };

        _userRepositoryMock
            .Setup(r => r.EmailExistsAsync("new.student@campus.edu"))
            .ReturnsAsync(false);

        _roleRepositoryMock
            .Setup(r => r.GetByNameAsync(RoleNames.Student))
            .ReturnsAsync(studentRole);

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => capturedUser = u)
            .Returns(Task.CompletedTask);

        _userRepositoryMock
            .Setup(r => r.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.RegisterAsync("  Nour Adel  ", "  New.Student@Campus.Edu ", "Pass@123");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.User);
        Assert.NotNull(capturedUser);
        Assert.Equal("Nour Adel", capturedUser!.FullName);
        Assert.Equal("new.student@campus.edu", capturedUser.Email);
        Assert.Equal(studentRole.Id, capturedUser.RoleId);
        Assert.Equal(RoleNames.Student, capturedUser.Role.Name);
        Assert.NotEqual("Pass@123", capturedUser.PasswordHash);

        var verifyResult = _passwordHasher.VerifyHashedPassword(capturedUser, capturedUser.PasswordHash, "Pass@123");
        Assert.Equal(PasswordVerificationResult.Success, verifyResult);

        _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_CaseInsensitive_ReturnsFailure()
    {
        _userRepositoryMock
            .Setup(r => r.EmailExistsAsync("existing@campus.edu"))
            .ReturnsAsync(true);

        var service = CreateService();

        var result = await service.RegisterAsync("Test User", "EXISTING@Campus.Edu", "Pass@123");

        Assert.False(result.Succeeded);
        Assert.Null(result.User);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));

        _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_CaseInsensitiveEmail_ReturnsSuccess()
    {
        var user = new User
        {
            Id = 10,
            FullName = "Amina Hassan",
            Email = "amina.student@campus.edu",
            IsActive = true,
            RoleId = 3,
            Role = new Role { Id = 3, Name = RoleNames.Student }
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Demo@1234");

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("amina.student@campus.edu"))
            .ReturnsAsync(user);

        var service = CreateService();

        var result = await service.LoginAsync("AMINA.Student@Campus.Edu", "Demo@1234");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.User);
        Assert.Equal(user.Id, result.User!.Id);
        Assert.Equal(RoleNames.Student, result.User.Role.Name);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsFailure()
    {
        var user = new User
        {
            Id = 10,
            FullName = "Amina Hassan",
            Email = "amina.student@campus.edu",
            IsActive = true,
            RoleId = 3,
            Role = new Role { Id = 3, Name = RoleNames.Student }
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Demo@1234");

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("amina.student@campus.edu"))
            .ReturnsAsync(user);

        var service = CreateService();

        var result = await service.LoginAsync("amina.student@campus.edu", "WrongPassword");

        Assert.False(result.Succeeded);
        Assert.Null(result.User);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsFailure()
    {
        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("unknown@campus.edu"))
            .ReturnsAsync((User?)null);

        var service = CreateService();

        var result = await service.LoginAsync("unknown@campus.edu", "Demo@1234");

        Assert.False(result.Succeeded);
        Assert.Null(result.User);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ReturnsFailure()
    {
        var user = new User
        {
            Id = 11,
            FullName = "Deactivated User",
            Email = "inactive@campus.edu",
            IsActive = false,
            RoleId = 3,
            Role = new Role { Id = 3, Name = RoleNames.Student }
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Demo@1234");

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("inactive@campus.edu"))
            .ReturnsAsync(user);

        var service = CreateService();

        var result = await service.LoginAsync("inactive@campus.edu", "Demo@1234");

        Assert.False(result.Succeeded);
        Assert.Null(result.User);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }
}
