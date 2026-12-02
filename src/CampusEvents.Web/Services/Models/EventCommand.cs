namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Input command used when creating or updating a campus event.
/// </summary>
public class EventCommand
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public DateTime? RegistrationDeadline { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int CategoryId { get; set; }
    public bool PublishImmediately { get; set; }
}
