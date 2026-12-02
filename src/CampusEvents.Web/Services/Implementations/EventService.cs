using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Implementations;

/// <summary>
/// Implements event discovery, filtering, ownership authorization, and lifecycle management.
/// </summary>
public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly ICategoryRepository _categoryRepository;

    public EventService(IEventRepository eventRepository, ICategoryRepository categoryRepository)
    {
        _eventRepository = eventRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyList<Event>> GetPublishedEventsAsync(
        string? searchTerm = null,
        int? categoryId = null,
        DateTime? date = null,
        bool onlyAvailable = false)
    {
        var events = await _eventRepository.GetPublishedAsync();
        IEnumerable<Event> query = events.Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(e =>
                e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Venue.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        if (date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(e => e.EventDate.Date == targetDate);
        }

        if (onlyAvailable)
        {
            var now = AppClock.Now;
            query = query.Where(e =>
                e.RemainingSeats > 0 &&
                e.EventDate >= now &&
                (!e.RegistrationDeadline.HasValue || now <= e.RegistrationDeadline.Value));
        }

        return query.OrderBy(e => e.EventDate).ToList();
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync()
    {
        return await _categoryRepository.GetAllAsync();
    }

    public async Task<IReadOnlyList<Event>> GetEventsForManagerAsync(int currentUserId, bool isAdmin)
    {
        return isAdmin
            ? await _eventRepository.GetAllAsync()
            : await _eventRepository.GetByOrganizerIdAsync(currentUserId);
    }

    public async Task<Event?> GetEventByIdAsync(int id)
    {
        return await _eventRepository.GetByIdAsync(id);
    }

    public async Task<EventResult> CreateEventAsync(EventCommand command, int organizerId)
    {
        var validationError = await ValidateEventCommandAsync(command);
        if (validationError is not null)
        {
            return EventResult.ValidationError(validationError);
        }

        var campusEvent = new Event
        {
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            EventDate = command.EventDate,
            RegistrationDeadline = command.RegistrationDeadline,
            Venue = command.Venue.Trim(),
            TotalCapacity = command.TotalCapacity,
            RemainingSeats = command.TotalCapacity,
            Status = command.PublishImmediately ? EventStatus.Published : EventStatus.Draft,
            CategoryId = command.CategoryId,
            OrganizerId = organizerId,
            CreatedAt = DateTime.UtcNow
        };

        await _eventRepository.AddAsync(campusEvent);
        await _eventRepository.SaveChangesAsync();

        return EventResult.Success(campusEvent);
    }

    public async Task<EventResult> UpdateEventAsync(int eventId, EventCommand command, int currentUserId, bool isAdmin)
    {
        var existingEvent = await _eventRepository.GetByIdAsync(eventId);
        if (existingEvent is null)
        {
            return EventResult.NotFound();
        }

        if (!CanManageEvent(existingEvent, currentUserId, isAdmin))
        {
            return EventResult.Forbidden();
        }

        if (existingEvent.Status == EventStatus.Cancelled)
        {
            return EventResult.ValidationError("A cancelled event cannot be edited.");
        }

        var validationError = await ValidateEventCommandAsync(command);
        if (validationError is not null)
        {
            return EventResult.ValidationError(validationError);
        }

        var bookedSeats = existingEvent.TotalCapacity - existingEvent.RemainingSeats;
        if (command.TotalCapacity < bookedSeats)
        {
            return EventResult.ValidationError(
                $"Total capacity cannot be less than already registered attendees ({bookedSeats}).");
        }

        existingEvent.Title = command.Title.Trim();
        existingEvent.Description = command.Description.Trim();
        existingEvent.EventDate = command.EventDate;
        existingEvent.RegistrationDeadline = command.RegistrationDeadline;
        existingEvent.Venue = command.Venue.Trim();
        existingEvent.CategoryId = command.CategoryId;
        existingEvent.TotalCapacity = command.TotalCapacity;
        existingEvent.RemainingSeats = command.TotalCapacity - bookedSeats;
        existingEvent.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync();

        return EventResult.Success(existingEvent);
    }

    public async Task<EventResult> PublishEventAsync(int eventId, int currentUserId, bool isAdmin)
    {
        var existingEvent = await _eventRepository.GetByIdAsync(eventId);
        if (existingEvent is null)
        {
            return EventResult.NotFound();
        }

        if (!CanManageEvent(existingEvent, currentUserId, isAdmin))
        {
            return EventResult.Forbidden();
        }

        if (existingEvent.Status == EventStatus.Cancelled)
        {
            return EventResult.ValidationError("A cancelled event cannot be published.");
        }

        if (existingEvent.Status == EventStatus.Published)
        {
            return EventResult.Success(existingEvent);
        }

        existingEvent.Status = EventStatus.Published;
        existingEvent.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync();

        return EventResult.Success(existingEvent);
    }

    public async Task<EventResult> CancelEventAsync(int eventId, int currentUserId, bool isAdmin)
    {
        var existingEvent = await _eventRepository.GetByIdAsync(eventId);
        if (existingEvent is null)
        {
            return EventResult.NotFound();
        }

        if (!CanManageEvent(existingEvent, currentUserId, isAdmin))
        {
            return EventResult.Forbidden();
        }

        if (existingEvent.Status == EventStatus.Cancelled)
        {
            return EventResult.ValidationError("This event is already cancelled.");
        }

        existingEvent.Status = EventStatus.Cancelled;
        existingEvent.UpdatedAt = DateTime.UtcNow;

        await _eventRepository.SaveChangesAsync();

        return EventResult.Success(existingEvent);
    }

    private static bool CanManageEvent(Event campusEvent, int currentUserId, bool isAdmin) =>
        isAdmin || campusEvent.OrganizerId == currentUserId;

    private async Task<string?> ValidateEventCommandAsync(EventCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
        {
            return "Event title is required.";
        }

        if (command.Title.Trim().Length > 150)
        {
            return "Event title cannot exceed 150 characters.";
        }

        if (string.IsNullOrWhiteSpace(command.Description))
        {
            return "Event description is required.";
        }

        if (command.Description.Trim().Length > 2000)
        {
            return "Event description cannot exceed 2000 characters.";
        }

        if (string.IsNullOrWhiteSpace(command.Venue))
        {
            return "Event venue is required.";
        }

        if (command.Venue.Trim().Length > 200)
        {
            return "Event venue cannot exceed 200 characters.";
        }

        if (command.EventDate == default)
        {
            return "A valid event date is required.";
        }

        if (command.RegistrationDeadline.HasValue && command.RegistrationDeadline.Value > command.EventDate)
        {
            return "Registration deadline cannot be later than the event start date and time.";
        }

        if (command.TotalCapacity <= 0)
        {
            return "Total capacity must be greater than zero.";
        }

        var category = await _categoryRepository.GetByIdAsync(command.CategoryId);
        if (category is null)
        {
            return "Please select a valid category.";
        }

        return null;
    }
}
