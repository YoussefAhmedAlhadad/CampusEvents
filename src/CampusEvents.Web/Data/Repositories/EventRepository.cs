using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IEventRepository"/>.
/// </summary>
public class EventRepository : IEventRepository
{
    private readonly AppDbContext _context;

    public EventRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Event>> GetPublishedAsync()
    {
        return await _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Where(e => e.Status == EventStatus.Published)
            .OrderBy(e => e.EventDate)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Event>> GetByOrganizerIdAsync(int organizerId)
    {
        return await _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Where(e => e.OrganizerId == organizerId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Event>> GetAllAsync()
    {
        return await _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    public async Task<Event?> GetByIdAsync(int id)
    {
        return await _context.Events
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task AddAsync(Event campusEvent)
    {
        await _context.Events.AddAsync(campusEvent);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
