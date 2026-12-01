using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.ViewModels.Admin;

/// <summary>
/// Display model for an event row in the administrator moderation table.
/// </summary>
public class AdminEventRowViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string OrganizerName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int RemainingSeats { get; set; }
    public EventStatus Status { get; set; }
}
