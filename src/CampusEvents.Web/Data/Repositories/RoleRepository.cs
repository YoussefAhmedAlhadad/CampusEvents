using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IRoleRepository"/>.
/// </summary>
public class RoleRepository : IRoleRepository
{
    private readonly AppDbContext _context;

    public RoleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Role?> GetByNameAsync(string roleName)
    {
        return await _context.Roles
            .FirstOrDefaultAsync(r => r.Name == roleName);
    }
}
