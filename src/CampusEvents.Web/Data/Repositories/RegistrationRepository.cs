using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IRegistrationRepository"/>.
/// </summary>
public class RegistrationRepository : IRegistrationRepository
{
    private readonly AppDbContext _context;

    public RegistrationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<EventRegistration?> GetByEventAndStudentAsync(int eventId, int studentId)
    {
        return await _context.EventRegistrations
            .Include(r => r.Event)
                .ThenInclude(e => e.Category)
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == studentId);
    }

    public async Task<IReadOnlyList<EventRegistration>> GetByStudentIdAsync(int studentId)
    {
        return await _context.EventRegistrations
            .AsNoTracking()
            .Include(r => r.Event)
                .ThenInclude(e => e.Category)
            .Include(r => r.Event)
                .ThenInclude(e => e.Organizer)
            .Where(r => r.StudentId == studentId)
            .OrderBy(r => r.Status == RegistrationStatus.Cancelled)
            .ThenByDescending(r => r.RegisteredAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<EventRegistration>> GetByEventIdAsync(int eventId)
    {
        return await _context.EventRegistrations
            .AsNoTracking()
            .Include(r => r.Student)
            .Where(r => r.EventId == eventId)
            .OrderBy(r => r.Status == RegistrationStatus.Cancelled)
            .ThenByDescending(r => r.RegisteredAt)
            .ToListAsync();
    }

    public async Task<int> CountConfirmedAsync()
    {
        return await _context.EventRegistrations
            .CountAsync(r => r.Status == RegistrationStatus.Confirmed);
    }

    public async Task AddAsync(EventRegistration registration)
    {
        await _context.EventRegistrations.AddAsync(registration);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
