namespace CampusEvents.Web.ViewModels.Admin;

/// <summary>
/// ViewModel for the administrator overview dashboard.
/// </summary>
public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int DraftEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int ConfirmedRegistrations { get; set; }
}
