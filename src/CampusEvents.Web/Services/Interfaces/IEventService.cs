using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Interfaces;

/// <summary>
/// Business logic contract for discovering, viewing, and managing campus events.
/// </summary>
public interface IEventService
{
    Task<IReadOnlyList<Event>> GetPublishedEventsAsync(
        string? searchTerm = null,
        int? categoryId = null,
        DateTime? date = null,
        bool onlyAvailable = false);

    Task<IReadOnlyList<Category>> GetCategoriesAsync();

    Task<IReadOnlyList<Event>> GetEventsForManagerAsync(int currentUserId, bool isAdmin);

    Task<Event?> GetEventByIdAsync(int id);

    Task<EventResult> CreateEventAsync(EventCommand command, int organizerId);

    Task<EventResult> UpdateEventAsync(int eventId, EventCommand command, int currentUserId, bool isAdmin);

    Task<EventResult> PublishEventAsync(int eventId, int currentUserId, bool isAdmin);

    Task<EventResult> CancelEventAsync(int eventId, int currentUserId, bool isAdmin);
}
