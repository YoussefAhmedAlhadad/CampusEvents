using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Represents the outcome of an administrative user-management action.
/// </summary>
public class AdminActionResult
{
    private AdminActionResult(
        ServiceResultStatus status,
        User? user,
        string? errorMessage,
        string? temporaryPassword = null)
    {
        Status = status;
        User = user;
        ErrorMessage = errorMessage;
        TemporaryPassword = temporaryPassword;
    }

    public ServiceResultStatus Status { get; }
    public bool Succeeded => Status == ServiceResultStatus.Success;
    public User? User { get; }
    public string? ErrorMessage { get; }
    public string? TemporaryPassword { get; }

    public static AdminActionResult Success(User user) => new(ServiceResultStatus.Success, user, null);
    public static AdminActionResult PasswordResetSuccess(User user, string temporaryPassword) =>
        new(ServiceResultStatus.Success, user, null, temporaryPassword);
    public static AdminActionResult ValidationError(string message) => new(ServiceResultStatus.ValidationError, null, message);
    public static AdminActionResult NotFound(string message = "User not found.") => new(ServiceResultStatus.NotFound, null, message);
}
