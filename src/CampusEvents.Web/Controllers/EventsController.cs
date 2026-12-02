using System.Security.Claims;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using CampusEvents.Web.ViewModels.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusEvents.Web.Controllers;

/// <summary>
/// Handles event discovery, details, and organizer/admin event management.
/// </summary>
public class EventsController : Controller
{
    private readonly IEventService _eventService;
    private readonly IRegistrationService _registrationService;

    public EventsController(IEventService eventService, IRegistrationService registrationService)
    {
        _eventService = eventService;
        _registrationService = registrationService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(
        string? searchTerm,
        int? categoryId,
        DateTime? date,
        bool onlyAvailable = false)
    {
        var events = await _eventService.GetPublishedEventsAsync(searchTerm, categoryId, date, onlyAvailable);
        var categories = await BuildCategorySelectListAsync(categoryId);

        var viewModel = new EventIndexViewModel
        {
            SearchTerm = searchTerm,
            CategoryId = categoryId,
            Date = date,
            OnlyAvailable = onlyAvailable,
            Categories = categories,
            Events = events.Select(MapToSummary).ToList()
        };

        return View(viewModel);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var campusEvent = await _eventService.GetEventByIdAsync(id);
        if (campusEvent is null)
        {
            return NotFound();
        }

        var isAuthenticated = User.Identity?.IsAuthenticated == true;
        var currentUserId = GetCurrentUserId();
        var isAdmin = IsAdmin();
        var canManage = isAuthenticated && (isAdmin || campusEvent.OrganizerId == currentUserId);

        if (campusEvent.Status == EventStatus.Draft && !canManage)
        {
            return isAuthenticated ? Forbid() : NotFound();
        }

        RegistrationStatus? studentRegistrationStatus = null;
        if (isAuthenticated && User.IsInRole(RoleNames.Student))
        {
            var existingRegistration = await _registrationService.GetStudentRegistrationForEventAsync(id, currentUserId);
            studentRegistrationStatus = existingRegistration?.Status;
        }

        var viewModel = new EventDetailsViewModel
        {
            Id = campusEvent.Id,
            Title = campusEvent.Title,
            Description = campusEvent.Description,
            EventDate = campusEvent.EventDate,
            RegistrationDeadline = campusEvent.RegistrationDeadline,
            Venue = campusEvent.Venue,
            TotalCapacity = campusEvent.TotalCapacity,
            RemainingSeats = campusEvent.RemainingSeats,
            Status = campusEvent.Status,
            CategoryName = campusEvent.Category?.Name ?? string.Empty,
            OrganizerName = campusEvent.Organizer?.FullName ?? string.Empty,
            CreatedAt = campusEvent.CreatedAt,
            UpdatedAt = campusEvent.UpdatedAt,
            CanManage = canManage,
            CurrentStudentRegistrationStatus = studentRegistrationStatus
        };

        return View(viewModel);
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    public async Task<IActionResult> MyEvents()
    {
        var events = await _eventService.GetEventsForManagerAsync(GetCurrentUserId(), IsAdmin());
        var viewModels = events.Select(MapToSummary).ToList();

        return View(viewModels);
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    public async Task<IActionResult> Create()
    {
        var defaultDate = AppClock.Now.AddDays(7);
        var truncatedDate = new DateTime(defaultDate.Year, defaultDate.Month, defaultDate.Day, defaultDate.Hour, defaultDate.Minute, 0);

        var viewModel = new EventFormViewModel
        {
            EventDate = truncatedDate,
            Categories = await BuildCategorySelectListAsync()
        };

        return View(viewModel);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await BuildCategorySelectListAsync(model.CategoryId);
            return View(model);
        }

        var command = MapToCommand(model);
        var result = await _eventService.CreateEventAsync(command, GetCurrentUserId());

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not create event.");
            model.Categories = await BuildCategorySelectListAsync(model.CategoryId);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Event \"{result.Event!.Title}\" has been created.";
        return RedirectToAction(nameof(MyEvents));
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var campusEvent = await _eventService.GetEventByIdAsync(id);
        if (campusEvent is null)
        {
            return NotFound();
        }

        if (!IsAdmin() && campusEvent.OrganizerId != GetCurrentUserId())
        {
            return Forbid();
        }

        var viewModel = new EventFormViewModel
        {
            Id = campusEvent.Id,
            Title = campusEvent.Title,
            Description = campusEvent.Description,
            EventDate = campusEvent.EventDate,
            RegistrationDeadline = campusEvent.RegistrationDeadline,
            Venue = campusEvent.Venue,
            TotalCapacity = campusEvent.TotalCapacity,
            RemainingSeats = campusEvent.RemainingSeats,
            CategoryId = campusEvent.CategoryId,
            Status = campusEvent.Status,
            Categories = await BuildCategorySelectListAsync(campusEvent.CategoryId)
        };

        return View(viewModel);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await BuildCategorySelectListAsync(model.CategoryId);
            return View(model);
        }

        var result = await _eventService.UpdateEventAsync(id, MapToCommand(model), GetCurrentUserId(), IsAdmin());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ServiceResultStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not update event.");
            model.Categories = await BuildCategorySelectListAsync(model.CategoryId);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Event \"{result.Event!.Title}\" has been updated.";
        return RedirectToAction(nameof(MyEvents));
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var result = await _eventService.PublishEventAsync(id, GetCurrentUserId(), IsAdmin());
        return HandleLifecycleResult(result, "Event has been published.");
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _eventService.CancelEventAsync(id, GetCurrentUserId(), IsAdmin());
        return HandleLifecycleResult(result, "Event has been cancelled.");
    }

    private IActionResult HandleLifecycleResult(EventResult result, string successMessage)
    {
        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ServiceResultStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Action could not be completed.";
        }
        else
        {
            TempData["SuccessMessage"] = successMessage;
        }

        return RedirectToAction(nameof(MyEvents));
    }

    private async Task<IReadOnlyList<SelectListItem>> BuildCategorySelectListAsync(int? selectedCategoryId = null)
    {
        var categories = await _eventService.GetCategoriesAsync();

        return categories
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = selectedCategoryId.HasValue && c.Id == selectedCategoryId.Value
            })
            .ToList();
    }

    private static EventSummaryViewModel MapToSummary(Event campusEvent) =>
        new()
        {
            Id = campusEvent.Id,
            Title = campusEvent.Title,
            Description = campusEvent.Description,
            EventDate = campusEvent.EventDate,
            RegistrationDeadline = campusEvent.RegistrationDeadline,
            Venue = campusEvent.Venue,
            TotalCapacity = campusEvent.TotalCapacity,
            RemainingSeats = campusEvent.RemainingSeats,
            Status = campusEvent.Status,
            CategoryName = campusEvent.Category?.Name ?? string.Empty,
            OrganizerName = campusEvent.Organizer?.FullName ?? string.Empty
        };

    private static EventCommand MapToCommand(EventFormViewModel model) =>
        new()
        {
            Title = model.Title,
            Description = model.Description,
            EventDate = model.EventDate,
            RegistrationDeadline = model.RegistrationDeadline,
            Venue = model.Venue,
            TotalCapacity = model.TotalCapacity,
            CategoryId = model.CategoryId,
            PublishImmediately = model.PublishImmediately
        };

    private int GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdValue, out var userId) ? userId : 0;
    }

    private bool IsAdmin() => User.IsInRole(RoleNames.Admin);
}
