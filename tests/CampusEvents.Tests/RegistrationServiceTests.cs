using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Implementations;
using CampusEvents.Web.Services.Models;
using Moq;

namespace CampusEvents.Tests;

public class RegistrationServiceTests
{
    private readonly Mock<IRegistrationRepository> _registrationRepositoryMock = new();
    private readonly Mock<IEventRepository> _eventRepositoryMock = new();

    private RegistrationService CreateService() =>
        new(_registrationRepositoryMock.Object, _eventRepositoryMock.Object);

    [Fact]
    public async Task RegisterAsync_WithEligiblePublishedEvent_CreatesRegistrationAndDecrementsSeats()
    {
        var campusEvent = new Event
        {
            Id = 1,
            Title = "MVC Workshop",
            EventDate = DateTime.UtcNow.AddDays(5),
            TotalCapacity = 30,
            RemainingSeats = 10,
            Status = EventStatus.Published
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(1, 50)).ReturnsAsync((EventRegistration?)null);

        EventRegistration? capturedRegistration = null;
        _registrationRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<EventRegistration>()))
            .Callback<EventRegistration>(reg => capturedRegistration = reg)
            .Returns(Task.CompletedTask);

        _registrationRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 1, studentId: 50);

        Assert.True(result.Succeeded);
        Assert.Equal(9, campusEvent.RemainingSeats);
        Assert.NotNull(capturedRegistration);
        Assert.Equal(1, capturedRegistration!.EventId);
        Assert.Equal(50, capturedRegistration.StudentId);
        Assert.Equal(RegistrationStatus.Confirmed, capturedRegistration.Status);

        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Once);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithCancelledPriorRegistration_ReactivatesRecordAndDecrementsSeats()
    {
        var campusEvent = new Event
        {
            Id = 1,
            EventDate = DateTime.UtcNow.AddDays(5),
            TotalCapacity = 30,
            RemainingSeats = 10,
            Status = EventStatus.Published
        };

        var cancelledRecord = new EventRegistration
        {
            Id = 99,
            EventId = 1,
            StudentId = 50,
            Status = RegistrationStatus.Cancelled,
            CancelledAt = DateTime.UtcNow.AddDays(-1)
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(1, 50)).ReturnsAsync(cancelledRecord);
        _registrationRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 1, studentId: 50);

        Assert.True(result.Succeeded);
        Assert.Equal(RegistrationStatus.Confirmed, cancelledRecord.Status);
        Assert.Null(cancelledRecord.CancelledAt);
        Assert.Equal(9, campusEvent.RemainingSeats);

        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventIsFull_ReturnsValidationError()
    {
        var campusEvent = new Event
        {
            Id = 2,
            EventDate = DateTime.UtcNow.AddDays(5),
            TotalCapacity = 20,
            RemainingSeats = 0,
            Status = EventStatus.Published
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(2, 50)).ReturnsAsync((EventRegistration?)null);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 2, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        Assert.Equal(0, campusEvent.RemainingSeats);

        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventIsCancelled_ReturnsValidationError()
    {
        var campusEvent = new Event
        {
            Id = 3,
            EventDate = DateTime.UtcNow.AddDays(5),
            TotalCapacity = 20,
            RemainingSeats = 15,
            Status = EventStatus.Cancelled
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(campusEvent);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 3, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventHasEnded_ReturnsValidationError()
    {
        var campusEvent = new Event
        {
            Id = 4,
            EventDate = DateTime.UtcNow.AddDays(-1),
            TotalCapacity = 20,
            RemainingSeats = 15,
            Status = EventStatus.Published
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(campusEvent);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 4, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenStudentAlreadyConfirmed_ReturnsValidationError()
    {
        var campusEvent = new Event
        {
            Id = 5,
            EventDate = DateTime.UtcNow.AddDays(5),
            TotalCapacity = 20,
            RemainingSeats = 10,
            Status = EventStatus.Published
        };

        var existingRegistration = new EventRegistration
        {
            Id = 12,
            EventId = 5,
            StudentId = 50,
            Status = RegistrationStatus.Confirmed
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(5, 50)).ReturnsAsync(existingRegistration);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 5, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        Assert.Equal(10, campusEvent.RemainingSeats);

        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WithConfirmedRegistration_CancelsAndIncrementsSeats()
    {
        var campusEvent = new Event
        {
            Id = 6,
            EventDate = DateTime.UtcNow.AddDays(4),
            TotalCapacity = 20,
            RemainingSeats = 10,
            Status = EventStatus.Published
        };

        var existingRegistration = new EventRegistration
        {
            Id = 20,
            EventId = 6,
            StudentId = 50,
            Status = RegistrationStatus.Confirmed,
            Event = campusEvent
        };

        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(6, 50)).ReturnsAsync(existingRegistration);
        _registrationRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 6, studentId: 50);

        Assert.True(result.Succeeded);
        Assert.Equal(RegistrationStatus.Cancelled, existingRegistration.Status);
        Assert.NotNull(existingRegistration.CancelledAt);
        Assert.Equal(11, campusEvent.RemainingSeats);

        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetEventRegistrationsAsync_ByNonOwnerOrganizer_ReturnsForbidden()
    {
        var campusEvent = new Event
        {
            Id = 7,
            Title = "Private Organizer Event",
            OrganizerId = 100
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(campusEvent);

        var service = CreateService();

        var result = await service.GetEventRegistrationsAsync(eventId: 7, currentUserId: 200, isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
        Assert.Empty(result.Registrations);
    }

    [Fact]
    public async Task GetEventRegistrationsAsync_ByAdmin_ReturnsAttendeeList()
    {
        var campusEvent = new Event
        {
            Id = 8,
            Title = "Campus Meetup",
            OrganizerId = 100
        };

        var attendees = new List<EventRegistration>
        {
            new() { Id = 1, EventId = 8, StudentId = 50, Status = RegistrationStatus.Confirmed }
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(8)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventIdAsync(8)).ReturnsAsync(attendees);

        var service = CreateService();

        var result = await service.GetEventRegistrationsAsync(eventId: 8, currentUserId: 999, isAdmin: true);

        Assert.True(result.Succeeded);
        Assert.Single(result.Registrations);
    }

    [Fact]
    public async Task RegisterAsync_WhenRegistrationDeadlineHasPassed_ReturnsValidationError()
    {
        var campusEvent = new Event
        {
            Id = 9,
            EventDate = AppClock.Now.AddDays(5),
            RegistrationDeadline = AppClock.Now.AddMinutes(-30),
            TotalCapacity = 30,
            RemainingSeats = 15,
            Status = EventStatus.Published
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(campusEvent);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 9, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        Assert.Equal("Registration deadline has passed.", result.ErrorMessage);
        Assert.Equal(15, campusEvent.RemainingSeats);

        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenRegistrationDeadlineIsInFuture_Succeeds()
    {
        var campusEvent = new Event
        {
            Id = 10,
            EventDate = AppClock.Now.AddDays(5),
            RegistrationDeadline = AppClock.Now.AddDays(2),
            TotalCapacity = 30,
            RemainingSeats = 15,
            Status = EventStatus.Published
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventAndStudentAsync(10, 50)).ReturnsAsync((EventRegistration?)null);
        _registrationRepositoryMock.Setup(r => r.AddAsync(It.IsAny<EventRegistration>())).Returns(Task.CompletedTask);
        _registrationRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 10, studentId: 50);

        Assert.True(result.Succeeded);
        Assert.Equal(14, campusEvent.RemainingSeats);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventDoesNotExist_ReturnsNotFound()
    {
        _eventRepositoryMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Event?)null);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 404, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventIsDraft_ReturnsValidationError()
    {
        var draftEvent = new Event
        {
            Id = 11,
            EventDate = AppClock.Now.AddDays(5),
            TotalCapacity = 30,
            RemainingSeats = 30,
            Status = EventStatus.Draft
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(11)).ReturnsAsync(draftEvent);

        var service = CreateService();

        var result = await service.RegisterAsync(eventId: 11, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _registrationRepositoryMock.Verify(r => r.AddAsync(It.IsAny<EventRegistration>()), Times.Never);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenRegistrationDoesNotExist_ReturnsNotFound()
    {
        _registrationRepositoryMock
            .Setup(r => r.GetByEventAndStudentAsync(12, 50))
            .ReturnsAsync((EventRegistration?)null);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 12, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenAlreadyCancelled_ReturnsValidationError()
    {
        var cancelledRegistration = new EventRegistration
        {
            Id = 30,
            EventId = 13,
            StudentId = 50,
            Status = RegistrationStatus.Cancelled,
            CancelledAt = AppClock.Now.AddDays(-1)
        };

        _registrationRepositoryMock
            .Setup(r => r.GetByEventAndStudentAsync(13, 50))
            .ReturnsAsync(cancelledRegistration);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 13, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenEventHasEnded_ReturnsValidationError()
    {
        var endedEvent = new Event
        {
            Id = 14,
            EventDate = AppClock.Now.AddHours(-2),
            TotalCapacity = 20,
            RemainingSeats = 10,
            Status = EventStatus.Published
        };

        var registration = new EventRegistration
        {
            Id = 31,
            EventId = 14,
            StudentId = 50,
            Status = RegistrationStatus.Confirmed,
            Event = endedEvent
        };

        _registrationRepositoryMock
            .Setup(r => r.GetByEventAndStudentAsync(14, 50))
            .ReturnsAsync(registration);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 14, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
        Assert.Equal(10, endedEvent.RemainingSeats);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenEventIsCancelled_ReturnsValidationError()
    {
        var cancelledEvent = new Event
        {
            Id = 15,
            EventDate = AppClock.Now.AddDays(4),
            TotalCapacity = 20,
            RemainingSeats = 10,
            Status = EventStatus.Cancelled
        };

        var registration = new EventRegistration
        {
            Id = 32,
            EventId = 15,
            StudentId = 50,
            Status = RegistrationStatus.Confirmed,
            Event = cancelledEvent
        };

        _registrationRepositoryMock
            .Setup(r => r.GetByEventAndStudentAsync(15, 50))
            .ReturnsAsync(registration);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 15, studentId: 50);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
        Assert.Equal(10, cancelledEvent.RemainingSeats);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenRemainingSeatsEqualsTotalCapacity_DoesNotExceedTotalCapacity()
    {
        var campusEvent = new Event
        {
            Id = 16,
            EventDate = AppClock.Now.AddDays(4),
            TotalCapacity = 20,
            RemainingSeats = 20,
            Status = EventStatus.Published
        };

        var registration = new EventRegistration
        {
            Id = 33,
            EventId = 16,
            StudentId = 50,
            Status = RegistrationStatus.Confirmed,
            Event = campusEvent
        };

        _registrationRepositoryMock
            .Setup(r => r.GetByEventAndStudentAsync(16, 50))
            .ReturnsAsync(registration);
        _registrationRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.CancelRegistrationAsync(eventId: 16, studentId: 50);

        Assert.True(result.Succeeded);
        Assert.Equal(RegistrationStatus.Cancelled, registration.Status);
        Assert.Equal(20, campusEvent.RemainingSeats);
        _registrationRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetEventRegistrationsAsync_ByOwnerOrganizer_ReturnsAttendeeList()
    {
        var campusEvent = new Event
        {
            Id = 17,
            Title = "Owner Event",
            OrganizerId = 100
        };

        var attendees = new List<EventRegistration>
        {
            new() { Id = 1, EventId = 17, StudentId = 50, Status = RegistrationStatus.Confirmed },
            new() { Id = 2, EventId = 17, StudentId = 51, Status = RegistrationStatus.Cancelled }
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(17)).ReturnsAsync(campusEvent);
        _registrationRepositoryMock.Setup(r => r.GetByEventIdAsync(17)).ReturnsAsync(attendees);

        var service = CreateService();

        var result = await service.GetEventRegistrationsAsync(eventId: 17, currentUserId: 100, isAdmin: false);

        Assert.True(result.Succeeded);
        Assert.Equal(campusEvent, result.Event);
        Assert.Equal(2, result.Registrations.Count);
    }

    [Fact]
    public async Task GetEventRegistrationsAsync_WhenEventDoesNotExist_ReturnsNotFound()
    {
        _eventRepositoryMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Event?)null);

        var service = CreateService();

        var result = await service.GetEventRegistrationsAsync(eventId: 404, currentUserId: 100, isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        Assert.Empty(result.Registrations);
    }
}
