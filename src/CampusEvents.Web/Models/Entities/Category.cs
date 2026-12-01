namespace CampusEvents.Web.Models.Entities;

/// <summary>
/// Represents an event category such as Workshop, Competition, or Meetup.
/// </summary>
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public ICollection<Event> Events { get; set; } = new List<Event>();
}
