namespace CampusEvents.Web.Models.Entities;

/// <summary>
/// Represents an authorization role assigned to platform users.
/// </summary>
public class Role
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<User> Users { get; set; } = new List<User>();
}
