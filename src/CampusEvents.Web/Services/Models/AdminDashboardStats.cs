namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Aggregate counts displayed on the administrator dashboard.
/// </summary>
public class AdminDashboardStats
{
    public int TotalUsers { get; set; }
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int DraftEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int ConfirmedRegistrations { get; set; }
}
