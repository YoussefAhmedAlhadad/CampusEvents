using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Data.Repositories.Interfaces;

/// <summary>
/// Data access abstraction for user accounts.
/// </summary>
public interface IUserRepository
{
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task AddAsync(User user);
    Task SaveChangesAsync();
}
