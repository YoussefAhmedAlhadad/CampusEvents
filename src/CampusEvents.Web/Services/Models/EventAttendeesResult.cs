using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Represents the outcome of loading an event's attendee list for an organizer or administrator.
/// </summary>
public class EventAttendeesResult
{
    private EventAttendeesResult(
        ServiceResultStatus status,
        Event? campusEvent,
        IReadOnlyList<EventRegistration> registrations,
        string? errorMessage)
    {
        Status = status;
        Event = campusEvent;
        Registrations = registrations;
        ErrorMessage = errorMessage;
    }

    public ServiceResultStatus Status { get; }
    public bool Succeeded => Status == ServiceResultStatus.Success;
    public Event? Event { get; }
    public IReadOnlyList<EventRegistration> Registrations { get; }
    public string? ErrorMessage { get; }

    public static EventAttendeesResult Success(Event campusEvent, IReadOnlyList<EventRegistration> registrations) =>
        new(ServiceResultStatus.Success, campusEvent, registrations, null);

    public static EventAttendeesResult NotFound(string message = "Event not found.") =>
        new(ServiceResultStatus.NotFound, null, Array.Empty<EventRegistration>(), message);

    public static EventAttendeesResult Forbidden(string message = "You are not authorized to view attendees for this event.") =>
        new(ServiceResultStatus.Forbidden, null, Array.Empty<EventRegistration>(), message);
}
