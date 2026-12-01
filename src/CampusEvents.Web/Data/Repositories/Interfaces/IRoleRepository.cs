using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Data.Repositories.Interfaces;

/// <summary>
/// Data access abstraction for authorization roles.
/// </summary>
public interface IRoleRepository
{
    Task<Role?> GetByNameAsync(string roleName);
}
