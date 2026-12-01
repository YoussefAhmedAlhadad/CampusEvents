using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Interfaces;

/// <summary>
/// Business logic contract for student event registrations and organizer attendee management.
/// </summary>
public interface IRegistrationService
{
    Task<RegistrationResult> RegisterAsync(int eventId, int studentId);
    Task<RegistrationResult> CancelRegistrationAsync(int eventId, int studentId);
    Task<IReadOnlyList<EventRegistration>> GetStudentRegistrationsAsync(int studentId);
    Task<EventRegistration?> GetStudentRegistrationForEventAsync(int eventId, int studentId);
    Task<EventAttendeesResult> GetEventRegistrationsAsync(int eventId, int currentUserId, bool isAdmin);
}
