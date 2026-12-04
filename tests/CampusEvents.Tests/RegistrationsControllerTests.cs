using System.Security.Claims;
using CampusEvents.Web.Controllers;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using CampusEvents.Web.ViewModels.Registrations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace CampusEvents.Tests;

public class RegistrationsControllerTests
{
    private readonly Mock<IRegistrationService> _registrationServiceMock = new();

    private RegistrationsController CreateController(int userId, string role, IUrlHelper? urlHelper = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = principal };

        var controller = new RegistrationsController(_registrationServiceMock.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };

        if (urlHelper is not null)
        {
            controller.Url = urlHelper;
        }

        return controller;
    }

    [Fact]
    public async Task Register_WhenServiceSucceeds_SetsSuccessTempDataAndRedirectsToDetails()
    {
        var registration = new EventRegistration { Id = 1, EventId = 5, StudentId = 42, Status = RegistrationStatus.Confirmed };
        _registrationServiceMock
            .Setup(s => s.RegisterAsync(5, 42))
            .ReturnsAsync(RegistrationResult.Success(registration));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Register(eventId: 5);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Events", redirect.ControllerName);
        Assert.Equal(5, redirect.RouteValues?["id"]);
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"));
        Assert.False(controller.TempData.ContainsKey("ErrorMessage"));
    }

    [Fact]
    public async Task Register_WhenServiceReturnsValidationError_SetsErrorTempDataAndRedirectsToDetails()
    {
        _registrationServiceMock
            .Setup(s => s.RegisterAsync(5, 42))
            .ReturnsAsync(RegistrationResult.ValidationError("Registration deadline has passed."));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Register(eventId: 5);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Events", redirect.ControllerName);
        Assert.Equal(5, redirect.RouteValues?["id"]);
        Assert.Equal("Registration deadline has passed.", controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task Register_WhenServiceReturnsNotFound_ReturnsNotFoundResult()
    {
        _registrationServiceMock
            .Setup(s => s.RegisterAsync(999, 42))
            .ReturnsAsync(RegistrationResult.NotFound("Event not found."));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Register(eventId: 999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Cancel_WhenServiceSucceeds_SetsSuccessTempDataAndRedirectsToDetails()
    {
        var registration = new EventRegistration { Id = 1, EventId = 5, StudentId = 42, Status = RegistrationStatus.Cancelled };
        _registrationServiceMock
            .Setup(s => s.CancelRegistrationAsync(5, 42))
            .ReturnsAsync(RegistrationResult.Success(registration));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Cancel(eventId: 5);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Events", redirect.ControllerName);
        Assert.Equal(5, redirect.RouteValues?["id"]);
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"));
    }

    [Fact]
    public async Task Cancel_WhenServiceSucceedsWithLocalReturnUrl_RedirectsToReturnUrl()
    {
        var registration = new EventRegistration { Id = 1, EventId = 5, StudentId = 42, Status = RegistrationStatus.Cancelled };
        _registrationServiceMock
            .Setup(s => s.CancelRegistrationAsync(5, 42))
            .ReturnsAsync(RegistrationResult.Success(registration));

        var urlHelperMock = new Mock<IUrlHelper>();
        urlHelperMock.Setup(u => u.IsLocalUrl("/Registrations/MyRegistrations")).Returns(true);

        var controller = CreateController(userId: 42, RoleNames.Student, urlHelperMock.Object);

        var result = await controller.Cancel(eventId: 5, returnUrl: "/Registrations/MyRegistrations");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Registrations/MyRegistrations", redirect.Url);
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"));
    }

    [Fact]
    public async Task Cancel_WhenServiceReturnsValidationError_SetsErrorTempDataAndRedirectsToDetails()
    {
        _registrationServiceMock
            .Setup(s => s.CancelRegistrationAsync(5, 42))
            .ReturnsAsync(RegistrationResult.ValidationError("Cannot cancel registration for a cancelled event."));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Cancel(eventId: 5);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Events", redirect.ControllerName);
        Assert.Equal(5, redirect.RouteValues?["id"]);
        Assert.Equal("Cannot cancel registration for a cancelled event.", controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task Cancel_WhenServiceReturnsNotFound_ReturnsNotFoundResult()
    {
        _registrationServiceMock
            .Setup(s => s.CancelRegistrationAsync(999, 42))
            .ReturnsAsync(RegistrationResult.NotFound("Registration record not found."));

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.Cancel(eventId: 999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task MyRegistrations_MapsRegistrationsToViewModelWithExpectedCanCancelFlags()
    {
        var now = AppClock.Now;
        var registrations = new List<EventRegistration>
        {
            new()
            {
                EventId = 1,
                StudentId = 42,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddHours(-3),
                Event = new Event
                {
                    Id = 1,
                    Title = "Open Upcoming Workshop",
                    Venue = "Lab 101",
                    EventDate = now.AddDays(3),
                    Status = EventStatus.Published,
                    Category = new Category { Id = 1, Name = "Workshop" }
                }
            },
            new()
            {
                EventId = 2,
                StudentId = 42,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddDays(-5),
                Event = new Event
                {
                    Id = 2,
                    Title = "Ended Seminar",
                    Venue = "Hall B",
                    EventDate = now.AddDays(-1),
                    Status = EventStatus.Published,
                    Category = new Category { Id = 2, Name = "Seminar" }
                }
            },
            new()
            {
                EventId = 3,
                StudentId = 42,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddDays(-1),
                Event = new Event
                {
                    Id = 3,
                    Title = "Cancelled Meetup",
                    Venue = "Courtyard",
                    EventDate = now.AddDays(4),
                    Status = EventStatus.Cancelled,
                    Category = new Category { Id = 3, Name = "Meetup" }
                }
            },
            new()
            {
                EventId = 4,
                StudentId = 42,
                Status = RegistrationStatus.Cancelled,
                RegisteredAt = now.AddDays(-2),
                CancelledAt = now.AddDays(-1),
                Event = new Event
                {
                    Id = 4,
                    Title = "Withdrawn Competition",
                    Venue = "Arena",
                    EventDate = now.AddDays(6),
                    Status = EventStatus.Published,
                    Category = new Category { Id = 4, Name = "Competition" }
                }
            }
        };

        _registrationServiceMock
            .Setup(s => s.GetStudentRegistrationsAsync(42))
            .ReturnsAsync(registrations);

        var controller = CreateController(userId: 42, RoleNames.Student);

        var result = await controller.MyRegistrations();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<IReadOnlyList<StudentRegistrationViewModel>>(viewResult.Model);
        Assert.Equal(4, model.Count);

        Assert.Equal("Open Upcoming Workshop", model[0].EventTitle);
        Assert.Equal("Workshop", model[0].CategoryName);
        Assert.Equal("Lab 101", model[0].Venue);
        Assert.False(model[0].IsEnded);
        Assert.True(model[0].CanCancel);

        Assert.True(model[1].IsEnded);
        Assert.False(model[1].CanCancel);

        Assert.Equal(EventStatus.Cancelled, model[2].EventStatus);
        Assert.False(model[2].CanCancel);

        Assert.Equal(RegistrationStatus.Cancelled, model[3].RegistrationStatus);
        Assert.NotNull(model[3].CancelledAt);
        Assert.False(model[3].CanCancel);
    }

    [Fact]
    public async Task EventAttendees_WhenServiceReturnsForbidden_ReturnsForbidResult()
    {
        _registrationServiceMock
            .Setup(s => s.GetEventRegistrationsAsync(7, 200, false))
            .ReturnsAsync(EventAttendeesResult.Forbidden());

        var controller = CreateController(userId: 200, RoleNames.Organizer);

        var result = await controller.EventAttendees(id: 7);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task EventAttendees_WhenServiceReturnsNotFound_ReturnsNotFoundResult()
    {
        _registrationServiceMock
            .Setup(s => s.GetEventRegistrationsAsync(404, 100, false))
            .ReturnsAsync(EventAttendeesResult.NotFound());

        var controller = CreateController(userId: 100, RoleNames.Organizer);

        var result = await controller.EventAttendees(id: 404);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task EventAttendees_ForEventOwner_ComputesConfirmedAndCancelledCountsAccurately()
    {
        var now = AppClock.Now;
        var campusEvent = new Event
        {
            Id = 8,
            Title = "MVC Architecture Workshop",
            EventDate = now.AddDays(5),
            Venue = "Room 301",
            TotalCapacity = 30,
            RemainingSeats = 28,
            Status = EventStatus.Published,
            OrganizerId = 100
        };

        var registrations = new List<EventRegistration>
        {
            new()
            {
                EventId = 8,
                StudentId = 1,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddHours(-5),
                Student = new User { Id = 1, FullName = "Amina Hassan", Email = "amina@campus.edu" }
            },
            new()
            {
                EventId = 8,
                StudentId = 2,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now.AddHours(-4),
                Student = new User { Id = 2, FullName = "Omar Khaled", Email = "omar@campus.edu" }
            },
            new()
            {
                EventId = 8,
                StudentId = 3,
                Status = RegistrationStatus.Cancelled,
                RegisteredAt = now.AddHours(-6),
                CancelledAt = now.AddHours(-2),
                Student = new User { Id = 3, FullName = "Nour Adel", Email = "nour@campus.edu" }
            }
        };

        _registrationServiceMock
            .Setup(s => s.GetEventRegistrationsAsync(8, 100, false))
            .ReturnsAsync(EventAttendeesResult.Success(campusEvent, registrations));

        var controller = CreateController(userId: 100, RoleNames.Organizer);

        var result = await controller.EventAttendees(id: 8);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<EventAttendeesViewModel>(viewResult.Model);

        Assert.Equal(8, model.EventId);
        Assert.Equal("MVC Architecture Workshop", model.EventTitle);
        Assert.Equal(2, model.ConfirmedCount);
        Assert.Equal(1, model.CancelledCount);
        Assert.Equal(3, model.Attendees.Count);
        Assert.Equal("Amina Hassan", model.Attendees[0].StudentName);
        Assert.Equal("amina@campus.edu", model.Attendees[0].StudentEmail);
    }
}
