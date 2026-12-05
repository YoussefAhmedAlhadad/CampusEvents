using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Implementations;

/// <summary>
/// Enforces registration eligibility, duplicate prevention, seat tracking, and attendee access rules.
/// </summary>
public class RegistrationService : IRegistrationService
{
    private readonly IRegistrationRepository _registrationRepository;
    private readonly IEventRepository _eventRepository;

    public RegistrationService(
        IRegistrationRepository registrationRepository,
        IEventRepository eventRepository)
    {
        _registrationRepository = registrationRepository;
        _eventRepository = eventRepository;
    }

    public async Task<RegistrationResult> RegisterAsync(int eventId, int studentId)
    {
        var campusEvent = await _eventRepository.GetByIdAsync(eventId);
        if (campusEvent is null)
        {
            return RegistrationResult.NotFound("Event not found.");
        }

        if (campusEvent.Status == EventStatus.Cancelled)
        {
            return RegistrationResult.ValidationError("Registration is closed because this event has been cancelled.");
        }

        if (campusEvent.Status != EventStatus.Published)
        {
            return RegistrationResult.ValidationError("Registration is not available for unpublished events.");
        }

        var now = AppClock.Now;

        if (campusEvent.EventDate <= now)
        {
            return RegistrationResult.ValidationError("Registration is closed because this event has already ended.");
        }

        if (campusEvent.RegistrationDeadline.HasValue && now > campusEvent.RegistrationDeadline.Value)
        {
            return RegistrationResult.ValidationError("Registration deadline has passed.");
        }

        var existingRegistration = await _registrationRepository.GetByEventAndStudentAsync(eventId, studentId);
        if (existingRegistration?.Status == RegistrationStatus.Confirmed)
        {
            return RegistrationResult.ValidationError("You are already registered for this event.");
        }

        if (campusEvent.RemainingSeats <= 0)
        {
            return RegistrationResult.ValidationError("Cannot register because there are no remaining seats.");
        }

        campusEvent.RemainingSeats -= 1;

        if (existingRegistration is not null)
        {
            // Reactivate previously cancelled record to respect the unique (EventId, StudentId) constraint.
            existingRegistration.Status = RegistrationStatus.Confirmed;
            existingRegistration.RegisteredAt = DateTime.UtcNow;
            existingRegistration.CancelledAt = null;

            await _registrationRepository.SaveChangesAsync();
            return RegistrationResult.Success(existingRegistration);
        }

        var registration = new EventRegistration
        {
            EventId = eventId,
            StudentId = studentId,
            RegisteredAt = DateTime.UtcNow,
            Status = RegistrationStatus.Confirmed
        };

        await _registrationRepository.AddAsync(registration);
        await _registrationRepository.SaveChangesAsync();

        return RegistrationResult.Success(registration);
    }

    public async Task<RegistrationResult> CancelRegistrationAsync(int eventId, int studentId)
    {
        var existingRegistration = await _registrationRepository.GetByEventAndStudentAsync(eventId, studentId);
        if (existingRegistration is null)
        {
            return RegistrationResult.NotFound("Registration record not found.");
        }

        if (existingRegistration.Status == RegistrationStatus.Cancelled)
        {
            return RegistrationResult.ValidationError("This registration has already been cancelled.");
        }

        var campusEvent = existingRegistration.Event ?? await _eventRepository.GetByIdAsync(eventId);
        if (campusEvent is null)
        {
            return RegistrationResult.NotFound("Associated event not found.");
        }

        if (campusEvent.Status == EventStatus.Cancelled)
        {
            return RegistrationResult.ValidationError("Cannot cancel registration for a cancelled event.");
        }

        if (campusEvent.EventDate <= AppClock.Now)
        {
            return RegistrationResult.ValidationError("Cannot cancel registration for an event that has already ended.");
        }

        existingRegistration.Status = RegistrationStatus.Cancelled;
        existingRegistration.CancelledAt = DateTime.UtcNow;

        if (campusEvent.RemainingSeats < campusEvent.TotalCapacity)
        {
            campusEvent.RemainingSeats += 1;
        }

        await _registrationRepository.SaveChangesAsync();

        return RegistrationResult.Success(existingRegistration);
    }

    public async Task<IReadOnlyList<EventRegistration>> GetStudentRegistrationsAsync(int studentId)
    {
        return await _registrationRepository.GetByStudentIdAsync(studentId);
    }

    public async Task<EventRegistration?> GetStudentRegistrationForEventAsync(int eventId, int studentId)
    {
        return await _registrationRepository.GetByEventAndStudentAsync(eventId, studentId);
    }

    public async Task<EventAttendeesResult> GetEventRegistrationsAsync(int eventId, int currentUserId, bool isAdmin)
    {
        var campusEvent = await _eventRepository.GetByIdAsync(eventId);
        if (campusEvent is null)
        {
            return EventAttendeesResult.NotFound();
        }

        if (!isAdmin && campusEvent.OrganizerId != currentUserId)
        {
            return EventAttendeesResult.Forbidden();
        }

        var registrations = await _registrationRepository.GetByEventIdAsync(eventId);
        return EventAttendeesResult.Success(campusEvent, registrations);
    }
}
