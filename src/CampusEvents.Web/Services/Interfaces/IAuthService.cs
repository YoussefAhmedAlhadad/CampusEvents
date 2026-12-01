using CampusEvents.Web.Services.Models;

namespace CampusEvents.Web.Services.Interfaces;

/// <summary>
/// Handles user registration and credential verification.
/// </summary>
public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string fullName, string email, string password);
    Task<AuthResult> LoginAsync(string email, string password);
}
