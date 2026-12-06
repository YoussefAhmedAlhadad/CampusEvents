using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Implementations;
using CampusEvents.Web.Services.Models;
using Moq;

namespace CampusEvents.Tests;

/// <summary>
/// Unit tests verifying filtering, creation, updating, publishing, cancellation, and deadline rules in <see cref="EventService"/>.
/// </summary>
public class EventServiceTests
{
    private readonly Mock<IEventRepository> _eventRepositoryMock = new();
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock = new();

    /// <summary>
    /// Creates an <see cref="EventService"/> instance backed by mocked event and category repositories.
    /// </summary>
    private EventService CreateService() =>
        new(_eventRepositoryMock.Object, _categoryRepositoryMock.Object);

    /// <summary>
    /// Verifies that searching published events matches the search term against event title, description, or venue.
    /// </summary>
    [Fact]
    public async Task GetPublishedEventsAsync_WithSearchTerm_MatchesTitleDescriptionOrVenue()
    {
        var future = DateTime.UtcNow.AddDays(5);
        var events = new List<Event>
        {
            new() { Id = 1, Title = "C# Workshop", Description = "Learn .NET", Venue = "Lab 1", EventDate = future, RemainingSeats = 10, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 },
            new() { Id = 2, Title = "Design Meetup", Description = "CSS Grid basics", Venue = "Robotics Hall", EventDate = future, RemainingSeats = 15, TotalCapacity = 30, Status = EventStatus.Published, CategoryId = 2 },
            new() { Id = 3, Title = "Robotics Fair", Description = "Hardware demo", Venue = "Main Courtyard", EventDate = future, RemainingSeats = 5, TotalCapacity = 10, Status = EventStatus.Published, CategoryId = 3 }
        };

        _eventRepositoryMock.Setup(r => r.GetPublishedAsync()).ReturnsAsync(events);

        var service = CreateService();

        var results = await service.GetPublishedEventsAsync(searchTerm: "robotics");

        Assert.Equal(2, results.Count);
        Assert.Contains(results, e => e.Id == 2); // matched Venue
        Assert.Contains(results, e => e.Id == 3); // matched Title
    }

    /// <summary>
    /// Verifies that filtering by category and availability excludes full or already-ended events.
    /// </summary>
    [Fact]
    public async Task GetPublishedEventsAsync_WithCategoryAndOnlyAvailable_FiltersOutFullAndEndedEvents()
    {
        var now = DateTime.UtcNow;
        var events = new List<Event>
        {
            new() { Id = 1, Title = "Open Workshop", Description = "Desc", Venue = "Lab 1", EventDate = now.AddDays(3), RemainingSeats = 5, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 },
            new() { Id = 2, Title = "Full Workshop", Description = "Desc", Venue = "Lab 2", EventDate = now.AddDays(4), RemainingSeats = 0, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 },
            new() { Id = 3, Title = "Ended Workshop", Description = "Desc", Venue = "Lab 3", EventDate = now.AddDays(-2), RemainingSeats = 10, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 },
            new() { Id = 4, Title = "Open Meetup", Description = "Desc", Venue = "Hall A", EventDate = now.AddDays(5), RemainingSeats = 12, TotalCapacity = 30, Status = EventStatus.Published, CategoryId = 2 }
        };

        _eventRepositoryMock.Setup(r => r.GetPublishedAsync()).ReturnsAsync(events);

        var service = CreateService();

        var results = await service.GetPublishedEventsAsync(categoryId: 1, onlyAvailable: true);

        Assert.Single(results);
        Assert.Equal(1, results[0].Id);
    }

    /// <summary>
    /// Verifies that filtering published events by date returns only events scheduled on the target day.
    /// </summary>
    [Fact]
    public async Task GetPublishedEventsAsync_WithDateFilter_ReturnsOnlyEventsOnTargetDate()
    {
        var targetDate = DateTime.UtcNow.Date.AddDays(10);
        var events = new List<Event>
        {
            new() { Id = 1, Title = "Morning Session", Description = "Desc", Venue = "Room 1", EventDate = targetDate.AddHours(10), RemainingSeats = 10, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 },
            new() { Id = 2, Title = "Next Day Session", Description = "Desc", Venue = "Room 2", EventDate = targetDate.AddDays(1).AddHours(10), RemainingSeats = 10, TotalCapacity = 20, Status = EventStatus.Published, CategoryId = 1 }
        };

        _eventRepositoryMock.Setup(r => r.GetPublishedAsync()).ReturnsAsync(events);

        var service = CreateService();

        var results = await service.GetPublishedEventsAsync(date: targetDate);

        Assert.Single(results);
        Assert.Equal(1, results[0].Id);
    }

    /// <summary>
    /// Verifies that creating an event with valid data trims the title, sets remaining seats to full capacity, and persists the event.
    /// </summary>
    [Fact]
    public async Task CreateEventAsync_WithValidCommand_CreatesEventWithRemainingSeatsEqualToCapacity()
    {
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Category { Id = 1, Name = "Workshop" });

        Event? capturedEvent = null;
        _eventRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Event>()))
            .Callback<Event>(e => capturedEvent = e)
            .Returns(Task.CompletedTask);

        _eventRepositoryMock
            .Setup(r => r.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var command = new EventCommand
        {
            Title = "  Clean Architecture Talk  ",
            Description = "Deep dive into services and repositories.",
            Venue = "Auditorium B",
            EventDate = DateTime.UtcNow.AddDays(7),
            TotalCapacity = 45,
            CategoryId = 1,
            PublishImmediately = true
        };

        var result = await service.CreateEventAsync(command, organizerId: 12);

        Assert.True(result.Succeeded);
        Assert.NotNull(capturedEvent);
        Assert.Equal("Clean Architecture Talk", capturedEvent!.Title);
        Assert.Equal(45, capturedEvent.TotalCapacity);
        Assert.Equal(45, capturedEvent.RemainingSeats);
        Assert.Equal(EventStatus.Published, capturedEvent.Status);
        Assert.Equal(12, capturedEvent.OrganizerId);

        _eventRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Event>()), Times.Once);
        _eventRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    /// <summary>
    /// Verifies that creating an event with zero or negative capacity returns a validation error without adding the event.
    /// </summary>
    [Fact]
    public async Task CreateEventAsync_WithNonPositiveCapacity_ReturnsValidationError()
    {
        var service = CreateService();
        var command = new EventCommand
        {
            Title = "Invalid Event",
            Description = "Valid description",
            Venue = "Room 101",
            EventDate = DateTime.UtcNow.AddDays(3),
            TotalCapacity = 0,
            CategoryId = 1
        };

        var result = await service.CreateEventAsync(command, organizerId: 12);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _eventRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Event>()), Times.Never);
    }

    /// <summary>
    /// Verifies that a non-owner non-admin user cannot update an existing event and receives a forbidden status.
    /// </summary>
    [Fact]
    public async Task UpdateEventAsync_ByNonOwnerOrganizer_ReturnsForbidden()
    {
        var existingEvent = new Event
        {
            Id = 5,
            Title = "Original Title",
            Description = "Original Desc",
            Venue = "Lab A",
            EventDate = DateTime.UtcNow.AddDays(10),
            TotalCapacity = 20,
            RemainingSeats = 20,
            Status = EventStatus.Published,
            CategoryId = 1,
            OrganizerId = 100
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existingEvent);

        var service = CreateService();
        var command = new EventCommand
        {
            Title = "Hacked Title",
            Description = "Updated Desc",
            Venue = "Lab B",
            EventDate = DateTime.UtcNow.AddDays(12),
            TotalCapacity = 25,
            CategoryId = 1
        };

        var result = await service.UpdateEventAsync(5, command, currentUserId: 200, isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
        Assert.Equal("Original Title", existingEvent.Title);
        _eventRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    /// <summary>
    /// Verifies that a non-owner non-admin user cannot cancel an event and receives a forbidden status.
    /// </summary>
    [Fact]
    public async Task CancelEventAsync_ByNonOwnerOrganizer_ReturnsForbidden()
    {
        var existingEvent = new Event
        {
            Id = 6,
            Title = "Protected Event",
            Status = EventStatus.Published,
            OrganizerId = 100
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(6)).ReturnsAsync(existingEvent);

        var service = CreateService();

        var result = await service.CancelEventAsync(6, currentUserId: 200, isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
        Assert.Equal(EventStatus.Published, existingEvent.Status);
        _eventRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    /// <summary>
    /// Verifies that an admin can update an event they do not own and remaining seats adjust for existing bookings.
    /// </summary>
    [Fact]
    public async Task UpdateEventAsync_ByAdmin_SucceedsEvenWhenNotOwner()
    {
        var existingEvent = new Event
        {
            Id = 7,
            Title = "Old Title",
            Description = "Old Desc",
            Venue = "Room 1",
            EventDate = DateTime.UtcNow.AddDays(8),
            TotalCapacity = 30,
            RemainingSeats = 25, // 5 already registered
            Status = EventStatus.Published,
            CategoryId = 1,
            OrganizerId = 100
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(existingEvent);
        _categoryRepositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(new Category { Id = 2, Name = "Seminar" });
        _eventRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();
        var command = new EventCommand
        {
            Title = "Admin Updated Title",
            Description = "Admin Updated Desc",
            Venue = "Main Hall",
            EventDate = DateTime.UtcNow.AddDays(9),
            TotalCapacity = 40,
            CategoryId = 2
        };

        var result = await service.UpdateEventAsync(7, command, currentUserId: 999, isAdmin: true);

        Assert.True(result.Succeeded);
        Assert.Equal("Admin Updated Title", existingEvent.Title);
        Assert.Equal(40, existingEvent.TotalCapacity);
        Assert.Equal(35, existingEvent.RemainingSeats); // 40 - 5 booked
        _eventRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    /// <summary>
    /// Verifies that the event owner can publish a draft event and persist the updated status.
    /// </summary>
    [Fact]
    public async Task PublishEventAsync_ByOwnerOrganizer_SetsStatusToPublished()
    {
        var existingEvent = new Event
        {
            Id = 8,
            Title = "Draft Event",
            Status = EventStatus.Draft,
            OrganizerId = 100
        };

        _eventRepositoryMock.Setup(r => r.GetByIdAsync(8)).ReturnsAsync(existingEvent);
        _eventRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.PublishEventAsync(8, currentUserId: 100, isAdmin: false);

        Assert.True(result.Succeeded);
        Assert.Equal(EventStatus.Published, existingEvent.Status);
        _eventRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    /// <summary>
    /// Verifies that creating an event with a registration deadline after the event date returns a validation error.
    /// </summary>
    [Fact]
    public async Task CreateEventAsync_WhenRegistrationDeadlineIsAfterEventDate_ReturnsValidationError()
    {
        var eventDate = AppClock.Now.AddDays(5);
        var command = new EventCommand
        {
            Title = "Deadline Test",
            Description = "Testing deadline validation",
            Venue = "Hall B",
            EventDate = eventDate,
            RegistrationDeadline = eventDate.AddHours(2),
            TotalCapacity = 30,
            CategoryId = 1
        };

        var service = CreateService();

        var result = await service.CreateEventAsync(command, organizerId: 12);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceResultStatus.ValidationError, result.Status);
        _eventRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Event>()), Times.Never);
    }

    /// <summary>
    /// Verifies that creating an event with a valid registration deadline stores the deadline on the created entity.
    /// </summary>
    [Fact]
    public async Task CreateEventAsync_WithValidRegistrationDeadline_SetsDeadlineOnEntity()
    {
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Category { Id = 1, Name = "Workshop" });

        Event? capturedEvent = null;
        _eventRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Event>()))
            .Callback<Event>(e => capturedEvent = e)
            .Returns(Task.CompletedTask);
        _eventRepositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var eventDate = AppClock.Now.AddDays(7);
        var deadline = eventDate.AddDays(-1);

        var command = new EventCommand
        {
            Title = "Valid Deadline Event",
            Description = "Testing valid deadline persistence",
            Venue = "Lab 101",
            EventDate = eventDate,
            RegistrationDeadline = deadline,
            TotalCapacity = 25,
            CategoryId = 1,
            PublishImmediately = true
        };

        var service = CreateService();

        var result = await service.CreateEventAsync(command, organizerId: 12);

        Assert.True(result.Succeeded);
        Assert.NotNull(capturedEvent);
        Assert.Equal(deadline, capturedEvent!.RegistrationDeadline);
    }

    /// <summary>
    /// Verifies that filtering available published events excludes events whose registration deadline has already passed.
    /// </summary>
    [Fact]
    public async Task GetPublishedEventsAsync_WithOnlyAvailable_ExcludesEventsPastRegistrationDeadline()
    {
        var events = new List<Event>
        {
            new()
            {
                Id = 1,
                Title = "Open Deadline Event",
                Description = "Desc",
                Venue = "Room 1",
                EventDate = AppClock.Now.AddDays(5),
                RegistrationDeadline = AppClock.Now.AddDays(2),
                RemainingSeats = 10,
                TotalCapacity = 20,
                Status = EventStatus.Published,
                CategoryId = 1
            },
            new()
            {
                Id = 2,
                Title = "Closed Deadline Event",
                Description = "Desc",
                Venue = "Room 2",
                EventDate = AppClock.Now.AddDays(5),
                RegistrationDeadline = AppClock.Now.AddHours(-2),
                RemainingSeats = 10,
                TotalCapacity = 20,
                Status = EventStatus.Published,
                CategoryId = 1
            }
        };

        _eventRepositoryMock.Setup(r => r.GetPublishedAsync()).ReturnsAsync(events);

        var service = CreateService();

        var results = await service.GetPublishedEventsAsync(onlyAvailable: true);

        Assert.Single(results);
        Assert.Equal(1, results[0].Id);
    }
}