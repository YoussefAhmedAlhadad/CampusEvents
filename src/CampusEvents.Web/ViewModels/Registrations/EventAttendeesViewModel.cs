using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.ViewModels.Registrations;

/// <summary>
/// Display model for an event's attendee list viewed by its organizer or an administrator.
/// </summary>
public class EventAttendeesViewModel
{
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int RemainingSeats { get; set; }
    public EventStatus EventStatus { get; set; }

    public int ConfirmedCount { get; set; }
    public int CancelledCount { get; set; }

    public IReadOnlyList<AttendeeRowViewModel> Attendees { get; set; } = Array.Empty<AttendeeRowViewModel>();
}

public class AttendeeRowViewModel
{
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public RegistrationStatus Status { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}
