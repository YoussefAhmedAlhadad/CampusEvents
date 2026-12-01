using CampusEvents.Web.Models.Entities;

namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Represents the outcome of a student registration or cancellation operation.
/// </summary>
public class RegistrationResult
{
    private RegistrationResult(ServiceResultStatus status, EventRegistration? registration, string? errorMessage)
    {
        Status = status;
        Registration = registration;
        ErrorMessage = errorMessage;
    }

    public ServiceResultStatus Status { get; }
    public bool Succeeded => Status == ServiceResultStatus.Success;
    public EventRegistration? Registration { get; }
    public string? ErrorMessage { get; }

    public static RegistrationResult Success(EventRegistration registration) =>
        new(ServiceResultStatus.Success, registration, null);

    public static RegistrationResult ValidationError(string message) =>
        new(ServiceResultStatus.ValidationError, null, message);

    public static RegistrationResult NotFound(string message = "Record not found.") =>
        new(ServiceResultStatus.NotFound, null, message);
}
