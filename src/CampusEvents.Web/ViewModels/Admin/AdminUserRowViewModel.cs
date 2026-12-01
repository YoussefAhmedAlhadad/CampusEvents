namespace CampusEvents.Web.ViewModels.Admin;

/// <summary>
/// Display model for a user row in the administrator user-management table.
/// </summary>
public class AdminUserRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsCurrentAdmin { get; set; }
}
