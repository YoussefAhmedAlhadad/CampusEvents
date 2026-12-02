using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.ViewModels.Events;

/// <summary>
/// Display model for an event card or management table row.
/// </summary>
public class EventSummaryViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public DateTime? RegistrationDeadline { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int RemainingSeats { get; set; }
    public EventStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string OrganizerName { get; set; } = string.Empty;

    public bool IsEnded => EventDate < AppClock.Now;
    public bool IsFull => RemainingSeats <= 0;
    public bool IsRegistrationClosed => RegistrationDeadline.HasValue && AppClock.Now > RegistrationDeadline.Value;
}
