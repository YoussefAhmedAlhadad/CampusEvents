using System.Security.Claims;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using CampusEvents.Web.ViewModels.Registrations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>
/// Handles student event registrations and organizer/admin attendee lists.
/// </summary>
[Authorize]
public class RegistrationsController : Controller
{
    private readonly IRegistrationService _registrationService;

    public RegistrationsController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int eventId)
    {
        var result = await _registrationService.RegisterAsync(eventId, GetCurrentUserId());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Registration failed.";
        }
        else
        {
            TempData["SuccessMessage"] = "You have been successfully registered for this event.";
        }

        return RedirectToAction("Details", "Events", new { id = eventId });
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int eventId, string? returnUrl = null)
    {
        var result = await _registrationService.CancelRegistrationAsync(eventId, GetCurrentUserId());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not cancel registration.";
        }
        else
        {
            TempData["SuccessMessage"] = "Your registration has been cancelled.";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Details", "Events", new { id = eventId });
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> MyRegistrations()
    {
        var registrations = await _registrationService.GetStudentRegistrationsAsync(GetCurrentUserId());

        var viewModels = registrations
            .Select(r => new StudentRegistrationViewModel
            {
                EventId = r.EventId,
                EventTitle = r.Event.Title,
                CategoryName = r.Event.Category?.Name ?? string.Empty,
                EventDate = r.Event.EventDate,
                Venue = r.Event.Venue,
                EventStatus = r.Event.Status,
                RegistrationStatus = r.Status,
                RegisteredAt = r.RegisteredAt,
                CancelledAt = r.CancelledAt
            })
            .ToList();

        return View(viewModels);
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Organizer},{RoleNames.Admin}")]
    public async Task<IActionResult> EventAttendees(int id)
    {
        var result = await _registrationService.GetEventRegistrationsAsync(id, GetCurrentUserId(), IsAdmin());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ServiceResultStatus.Forbidden)
        {
            return Forbid();
        }

        var campusEvent = result.Event!;
        var attendees = result.Registrations
            .Select(r => new AttendeeRowViewModel
            {
                StudentName = r.Student?.FullName ?? string.Empty,
                StudentEmail = r.Student?.Email ?? string.Empty,
                Status = r.Status,
                RegisteredAt = r.RegisteredAt,
                CancelledAt = r.CancelledAt
            })
            .ToList();

        var viewModel = new EventAttendeesViewModel
        {
            EventId = campusEvent.Id,
            EventTitle = campusEvent.Title,
            EventDate = campusEvent.EventDate,
            Venue = campusEvent.Venue,
            TotalCapacity = campusEvent.TotalCapacity,
            RemainingSeats = campusEvent.RemainingSeats,
            EventStatus = campusEvent.Status,
            ConfirmedCount = attendees.Count(a => a.Status == RegistrationStatus.Confirmed),
            CancelledCount = attendees.Count(a => a.Status == RegistrationStatus.Cancelled),
            Attendees = attendees
        };

        return View(viewModel);
    }

    private int GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdValue, out var userId) ? userId : 0;
    }

    private bool IsAdmin() => User.IsInRole(RoleNames.Admin);
}
