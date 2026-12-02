using System.ComponentModel.DataAnnotations;
using CampusEvents.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusEvents.Web.ViewModels.Events;

/// <summary>
/// Input model for creating or editing a campus event.
/// </summary>
public class EventFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Event title is required.")]
    [StringLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
    [Display(Name = "Event Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Event description is required.")]
    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Event date and time are required.")]
    [Display(Name = "Date & Time")]
    public DateTime EventDate { get; set; }

    [Display(Name = "Registration Deadline (Optional)")]
    public DateTime? RegistrationDeadline { get; set; }

    [Required(ErrorMessage = "Venue is required.")]
    [StringLength(200, ErrorMessage = "Venue cannot exceed 200 characters.")]
    [Display(Name = "Venue")]
    public string Venue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Total capacity is required.")]
    [Range(1, 100000, ErrorMessage = "Total capacity must be at least 1.")]
    [Display(Name = "Total Capacity")]
    public int TotalCapacity { get; set; } = 30;

    [Required(ErrorMessage = "Please select a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Publish immediately")]
    public bool PublishImmediately { get; set; } = true;

    public EventStatus Status { get; set; }
    public int RemainingSeats { get; set; }

    public IReadOnlyList<SelectListItem> Categories { get; set; } = Array.Empty<SelectListItem>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RegistrationDeadline.HasValue && RegistrationDeadline.Value > EventDate)
        {
            yield return new ValidationResult(
                "Registration deadline cannot be later than the event start date and time.",
                new[] { nameof(RegistrationDeadline) });
        }
    }
}
