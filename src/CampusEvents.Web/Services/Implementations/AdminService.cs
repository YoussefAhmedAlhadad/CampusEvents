using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Web.Services.Implementations;

/// <summary>
/// Implements administrator dashboard statistics, user status moderation, and event oversight.
/// </summary>
public class AdminService : IAdminService
{
    public const string DefaultTemporaryPassword = "Reset@1234";

    private readonly IUserRepository _userRepository;
    private readonly IEventRepository _eventRepository;
    private readonly IRegistrationRepository _registrationRepository;
    private readonly IEventService _eventService;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AdminService(
        IUserRepository userRepository,
        IEventRepository eventRepository,
        IRegistrationRepository registrationRepository,
        IEventService eventService,
        IPasswordHasher<User> passwordHasher)
    {
        _userRepository = userRepository;
        _eventRepository = eventRepository;
        _registrationRepository = registrationRepository;
        _eventService = eventService;
        _passwordHasher = passwordHasher;
    }

    public async Task<AdminDashboardStats> GetDashboardStatsAsync()
    {
        var users = await _userRepository.GetAllAsync();
        var events = await _eventRepository.GetAllAsync();
        var confirmedRegistrations = await _registrationRepository.CountConfirmedAsync();

        return new AdminDashboardStats
        {
            TotalUsers = users.Count,
            TotalEvents = events.Count,
            PublishedEvents = events.Count(e => e.Status == EventStatus.Published),
            DraftEvents = events.Count(e => e.Status == EventStatus.Draft),
            CancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
            ConfirmedRegistrations = confirmedRegistrations
        };
    }

    public async Task<IReadOnlyList<User>> GetAllUsersAsync()
    {
        return await _userRepository.GetAllAsync();
    }

    public async Task<AdminActionResult> ToggleUserActiveAsync(int targetUserId, int currentAdminId)
    {
        if (targetUserId == currentAdminId)
        {
            return AdminActionResult.ValidationError("You cannot deactivate or modify your own administrator account status.");
        }

        var user = await _userRepository.GetByIdAsync(targetUserId);
        if (user is null)
        {
            return AdminActionResult.NotFound("User not found.");
        }

        user.IsActive = !user.IsActive;
        await _userRepository.SaveChangesAsync();

        return AdminActionResult.Success(user);
    }

    public async Task<AdminActionResult> ResetUserPasswordAsync(int targetUserId, int currentAdminId)
    {
        if (targetUserId == currentAdminId)
        {
            return AdminActionResult.ValidationError("You cannot reset your own administrator password from here.");
        }

        var user = await _userRepository.GetByIdAsync(targetUserId);
        if (user is null)
        {
            return AdminActionResult.NotFound("User not found.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, DefaultTemporaryPassword);
        await _userRepository.SaveChangesAsync();

        return AdminActionResult.PasswordResetSuccess(user, DefaultTemporaryPassword);
    }

    public async Task<IReadOnlyList<Event>> GetAllEventsAsync()
    {
        return await _eventRepository.GetAllAsync();
    }

    public async Task<EventResult> PublishEventAsync(int eventId, int currentAdminId)
    {
        return await _eventService.PublishEventAsync(eventId, currentAdminId, isAdmin: true);
    }

    public async Task<EventResult> CancelEventAsync(int eventId, int currentAdminId)
    {
        return await _eventService.CancelEventAsync(eventId, currentAdminId, isAdmin: true);
    }
}
