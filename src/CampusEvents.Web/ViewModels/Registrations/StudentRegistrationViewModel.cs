using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.ViewModels.Registrations;

/// <summary>
/// Display model for a student's event registration entry.
/// </summary>
public class StudentRegistrationViewModel
{
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Venue { get; set; } = string.Empty;
    public EventStatus EventStatus { get; set; }
    public RegistrationStatus RegistrationStatus { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public bool IsEnded => EventDate <= AppClock.Now;
    public bool CanCancel =>
        RegistrationStatus == RegistrationStatus.Confirmed &&
        EventStatus != EventStatus.Cancelled &&
        !IsEnded;
}
