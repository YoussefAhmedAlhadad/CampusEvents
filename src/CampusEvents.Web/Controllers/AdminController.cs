using System.Security.Claims;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using CampusEvents.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Web.Controllers;

/// <summary>
/// Provides platform statistics, user moderation, and event oversight for administrators.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : Controller
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Dashboard));

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var stats = await _adminService.GetDashboardStatsAsync();

        var viewModel = new AdminDashboardViewModel
        {
            TotalUsers = stats.TotalUsers,
            TotalEvents = stats.TotalEvents,
            PublishedEvents = stats.PublishedEvents,
            DraftEvents = stats.DraftEvents,
            CancelledEvents = stats.CancelledEvents,
            ConfirmedRegistrations = stats.ConfirmedRegistrations
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var currentAdminId = GetCurrentUserId();
        var users = await _adminService.GetAllUsersAsync();

        var viewModels = users
            .Select(u => new AdminUserRowViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                RoleName = u.Role?.Name ?? string.Empty,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                IsCurrentAdmin = u.Id == currentAdminId
            })
            .ToList();

        return View(viewModels);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus(int id)
    {
        var result = await _adminService.ToggleUserActiveAsync(id, GetCurrentUserId());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded || result.User is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not update user status.";
        }
        else
        {
            var actionText = result.User.IsActive ? "activated" : "deactivated";
            TempData["SuccessMessage"] = $"Account for {result.User.FullName} has been {actionText}.";
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetUserPassword(int id)
    {
        var result = await _adminService.ResetUserPasswordAsync(id, GetCurrentUserId());

        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded || result.User is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not reset user password.";
        }
        else
        {
            TempData["SuccessMessage"] =
                $"Password for {result.User.FullName} has been reset. Temporary password: {result.TemporaryPassword}";
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> Events()
    {
        var events = await _adminService.GetAllEventsAsync();

        var viewModels = events
            .Select(e => new AdminEventRowViewModel
            {
                Id = e.Id,
                Title = e.Title,
                CategoryName = e.Category?.Name ?? string.Empty,
                OrganizerName = e.Organizer?.FullName ?? string.Empty,
                EventDate = e.EventDate,
                Venue = e.Venue,
                TotalCapacity = e.TotalCapacity,
                RemainingSeats = e.RemainingSeats,
                Status = e.Status
            })
            .ToList();

        return View(viewModels);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishEvent(int id)
    {
        var result = await _adminService.PublishEventAsync(id, GetCurrentUserId());
        return HandleEventModerationResult(result, "Event has been published.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelEvent(int id)
    {
        var result = await _adminService.CancelEventAsync(id, GetCurrentUserId());
        return HandleEventModerationResult(result, "Event has been cancelled.");
    }

    private IActionResult HandleEventModerationResult(EventResult result, string successMessage)
    {
        if (result.Status == ServiceResultStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Moderation action could not be completed.";
        }
        else
        {
            TempData["SuccessMessage"] = successMessage;
        }

        return RedirectToAction(nameof(Events));
    }

    private int GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdValue, out var userId) ? userId : 0;
    }
}
