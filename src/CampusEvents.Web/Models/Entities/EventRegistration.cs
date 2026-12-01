using CampusEvents.Web.Models.Enums;

namespace CampusEvents.Web.Models.Entities;

/// <summary>
/// Represents a student's registration record for a specific campus event.
/// </summary>
public class EventRegistration
{
    public int Id { get; set; }

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public int StudentId { get; set; }
    public User Student { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAt { get; set; }

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Confirmed;
}
