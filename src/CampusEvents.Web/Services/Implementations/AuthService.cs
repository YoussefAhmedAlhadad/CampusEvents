using CampusEvents.Web.Data.Repositories.Interfaces;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Services.Interfaces;
using CampusEvents.Web.Services.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Web.Services.Implementations;

/// <summary>
/// Implements account registration and login using <see cref="IPasswordHasher{User}"/>.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher<User> passwordHasher)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<AuthResult> RegisterAsync(string fullName, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return AuthResult.Failure("Full name, email, and password are required.");
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        if (await _userRepository.EmailExistsAsync(normalizedEmail))
        {
            return AuthResult.Failure("An account with this email already exists.");
        }

        var studentRole = await _roleRepository.GetByNameAsync(RoleNames.Student);
        if (studentRole is null)
        {
            return AuthResult.Failure("Default student role is not configured.");
        }

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = normalizedEmail,
            RoleId = studentRole.Id,
            Role = studentRole,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, password);

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        return AuthResult.Success(user);
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(normalizedEmail);

        if (user is null)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            return AuthResult.Failure("This account is deactivated. Please contact an administrator.");
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            await _userRepository.SaveChangesAsync();
        }

        return AuthResult.Success(user);
    }
}
