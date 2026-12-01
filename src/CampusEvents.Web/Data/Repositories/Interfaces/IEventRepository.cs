using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Data.Repositories.Interfaces;

/// <summary>
/// Data access abstraction for campus events.
/// </summary>
public interface IEventRepository
{
    Task<IReadOnlyList<Event>> GetPublishedAsync();
    Task<IReadOnlyList<Event>> GetByOrganizerIdAsync(int organizerId);
    Task<IReadOnlyList<Event>> GetAllAsync();
    Task<Event?> GetByIdAsync(int id);
    Task AddAsync(Event campusEvent);
    Task SaveChangesAsync();
}
