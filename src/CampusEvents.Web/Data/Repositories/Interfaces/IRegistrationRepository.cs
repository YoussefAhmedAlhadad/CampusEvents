using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Data.Repositories.Interfaces;

/// <summary>
/// Data access abstraction for student event registrations.
/// </summary>
public interface IRegistrationRepository
{
    Task<EventRegistration?> GetByEventAndStudentAsync(int eventId, int studentId);
    Task<IReadOnlyList<EventRegistration>> GetByStudentIdAsync(int studentId);
    Task<IReadOnlyList<EventRegistration>> GetByEventIdAsync(int eventId);
    Task<int> CountConfirmedAsync();
    Task AddAsync(EventRegistration registration);
    Task SaveChangesAsync();
}
