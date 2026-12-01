using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Represents the outcome of an event management operation.
/// </summary>
public class EventResult
{
    private EventResult(ServiceResultStatus status, Event? campusEvent, string? errorMessage)
    {
        Status = status;
        Event = campusEvent;
        ErrorMessage = errorMessage;
    }

    public ServiceResultStatus Status { get; }
    public bool Succeeded => Status == ServiceResultStatus.Success;
    public Event? Event { get; }
    public string? ErrorMessage { get; }

    public static EventResult Success(Event campusEvent) => new(ServiceResultStatus.Success, campusEvent, null);
    public static EventResult ValidationError(string message) => new(ServiceResultStatus.ValidationError, null, message);
    public static EventResult NotFound(string message = "Event not found.") => new(ServiceResultStatus.NotFound, null, message);
    public static EventResult Forbidden(string message = "You are not authorized to modify this event.") => new(ServiceResultStatus.Forbidden, null, message);
}
