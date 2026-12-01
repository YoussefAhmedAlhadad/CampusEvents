using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusEvents.Web.ViewModels.Events;

/// <summary>
/// ViewModel for browsing, searching, and filtering published events.
/// </summary>
public class EventIndexViewModel
{
    public string? SearchTerm { get; set; }

    public int? CategoryId { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Date { get; set; }

    public bool OnlyAvailable { get; set; }

    public IReadOnlyList<SelectListItem> Categories { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<EventSummaryViewModel> Events { get; set; } = Array.Empty<EventSummaryViewModel>();
}
