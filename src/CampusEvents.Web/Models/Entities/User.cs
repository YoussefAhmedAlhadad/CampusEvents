namespace CampusEvents.Web.Models.Entities;

/// <summary>
/// Represents a registered platform user (Admin, Organizer, or Student).
/// </summary>
public class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
