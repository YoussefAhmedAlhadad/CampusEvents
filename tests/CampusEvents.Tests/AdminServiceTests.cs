using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Implementations;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace CampusEvents.Tests;

public class AdminServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IEventRepository> _eventRepositoryMock = new();
    private readonly Mock<IRegistrationRepository> _registrationRepositoryMock = new();
    private readonly Mock<IEventService> _eventServiceMock = new();
    private readonly PasswordHasher<User> _passwordHasher = new();

    private AdminService CreateService() =>
        new(
            _userRepositoryMock.Object,
            _eventRepositoryMock.Object,
            _registrationRepositoryMock.Object,
            _eventServiceMock.Object,
            _passwordHasher);

    [Fact]
    public async Task GetDashboardStatsAsync_ReturnsAccuratePlatformCounts()
    {
        var users = new List<User>
        {
            new() { Id = 1, FullName = "Admin" },
            new() { Id = 2, FullName = "Organizer" },
            new() { Id = 3, FullName = "Student 1" },
            new() { Id = 4, FullName = "Student 2" }
        };

        var events = new List<Event>
        {
            new() { Id = 1, Status = EventStatus.Published },
            new() { Id = 2, Status = EventStatus.Published },
            new() { Id = 3, Status = EventStatus.Draft },
            new() { Id = 4, Status = EventStatus.Cancelled }
        };

        _userRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(users);
        _eventRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(events);
        _registrationRepositoryMock.Setup(r => r.CountConfirmedAsync()).ReturnsAsync(12);

        var service = CreateService();

        var stats = await service.GetDashboardStatsAsync();

        Assert.Equal(4, stats.TotalUsers);
        Assert.Equal(4, stats.TotalEvents);
        Assert.Equal(2, stats.PublishedEvents);
        Assert.Equal(1, stats.DraftEvents);
        Assert.Equal(1, stats.CancelledEvents);
        Assert.Equal(12, stats.ConfirmedRegistrations);
    }

    [Fact]
    public async Task ToggleUserActiveAsync_ForAnotherUser_TogglesIsActiveAndSaves()
    {
        var targetUser = new User
        {
            Id = 5,
            FullName = "Amina Hassan",
            IsActive = true
        };

        _userRepositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(targetUser);
        _userRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var firstToggle = await service.ToggleUserActiveAsync(targetUserId: 5, currentAdminId: 1);

        Assert.True(firstToggle.Succeeded);
        Assert.False(targetUser.IsActive);

        var secondToggle = await service.ToggleUserActiveAsync(targetUserId: 5, currentAdminId: 1);

        Assert.True(secondToggle.Succeeded);
        Assert.True(targetUser.IsActive);

        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task ToggleUserActiveAsync_ForSelf_ReturnsValidationErrorAndDoesNotSave()
    {
        var service = CreateService();

        var result = await service.ToggleUserActiveAsync(targetUserId: 1, currentAdminId: 1);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _userRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ToggleUserActiveAsync_WhenUserNotFound_ReturnsNotFound()
    {
        _userRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var service = CreateService();

        var result = await service.ToggleUserActiveAsync(targetUserId: 999, currentAdminId: 1);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task PublishEventAsync_DelegatesToEventServiceWithIsAdminTrue()
    {
        var campusEvent = new Event { Id = 10, Status = EventStatus.Published };
        _eventServiceMock
            .Setup(s => s.PublishEventAsync(10, 1, true))
            .ReturnsAsync(EventResult.Success(campusEvent));

        var service = CreateService();

        var result = await service.PublishEventAsync(10, currentAdminId: 1);

        Assert.True(result.Succeeded);
        _eventServiceMock.Verify(s => s.PublishEventAsync(10, 1, true), Times.Once);
    }

    [Fact]
    public async Task CancelEventAsync_DelegatesToEventServiceWithIsAdminTrue()
    {
        var campusEvent = new Event { Id = 11, Status = EventStatus.Cancelled };
        _eventServiceMock
            .Setup(s => s.CancelEventAsync(11, 1, true))
            .ReturnsAsync(EventResult.Success(campusEvent));

        var service = CreateService();

        var result = await service.CancelEventAsync(11, currentAdminId: 1);

        Assert.True(result.Succeeded);
        _eventServiceMock.Verify(s => s.CancelEventAsync(11, 1, true), Times.Once);
    }

    [Fact]
    public async Task ResetUserPasswordAsync_ForAnotherUser_HashesTemporaryPasswordAndSaves()
    {
        var targetUser = new User
        {
            Id = 5,
            FullName = "Amina Hassan",
            Email = "amina.student@campus.edu",
            PasswordHash = "old-hash"
        };

        _userRepositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(targetUser);
        _userRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.ResetUserPasswordAsync(targetUserId: 5, currentAdminId: 1);

        Assert.True(result.Succeeded);
        Assert.Equal(AdminService.DefaultTemporaryPassword, result.TemporaryPassword);
        Assert.NotEqual("old-hash", targetUser.PasswordHash);
        Assert.NotEqual(AdminService.DefaultTemporaryPassword, targetUser.PasswordHash);

        var verifyResult = _passwordHasher.VerifyHashedPassword(
            targetUser,
            targetUser.PasswordHash,
            AdminService.DefaultTemporaryPassword);
        Assert.Equal(PasswordVerificationResult.Success, verifyResult);

        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ResetUserPasswordAsync_ForSelf_ReturnsValidationErrorAndDoesNotSave()
    {
        var service = CreateService();

        var result = await service.ResetUserPasswordAsync(targetUserId: 1, currentAdminId: 1);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _userRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ResetUserPasswordAsync_WhenUserNotFound_ReturnsNotFound()
    {
        _userRepositoryMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((User?)null);

        var service = CreateService();

        var result = await service.ResetUserPasswordAsync(targetUserId: 999, currentAdminId: 1);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
