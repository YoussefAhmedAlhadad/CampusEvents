using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Data.Repositories.Interfaces;

/// <summary>
/// Data access abstraction for event categories.
/// </summary>
public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
}
