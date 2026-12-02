using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.Models.Entities;

/// <summary>
/// Represents a campus event published and managed by an organizer.
/// </summary>
public class Event
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime EventDate { get; set; }

    public DateTime? RegistrationDeadline { get; set; }

    public string Venue { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }

    public int RemainingSeats { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int OrganizerId { get; set; }
    public User Organizer { get; set; } = null!;

    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
