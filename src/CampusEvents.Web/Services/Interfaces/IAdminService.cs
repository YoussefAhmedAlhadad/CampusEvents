using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Interfaces;

/// <summary>
/// Business logic contract for platform administration, statistics, user moderation, and event oversight.
/// </summary>
public interface IAdminService
{
    Task<AdminDashboardStats> GetDashboardStatsAsync();
    Task<IReadOnlyList<User>> GetAllUsersAsync();
    Task<AdminActionResult> ToggleUserActiveAsync(int targetUserId, int currentAdminId);
    Task<AdminActionResult> ResetUserPasswordAsync(int targetUserId, int currentAdminId);
    Task<IReadOnlyList<Event>> GetAllEventsAsync();
    Task<EventResult> PublishEventAsync(int eventId, int currentAdminId);
    Task<EventResult> CancelEventAsync(int eventId, int currentAdminId);
}
