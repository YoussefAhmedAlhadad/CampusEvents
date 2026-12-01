namespace CampusEvents.Web.Services.Models;

/// <summary>
/// Categorizes the outcome of a service operation for clean controller mapping.
/// </summary>
public enum ServiceResultStatus
{
    Success = 0,
    ValidationError = 1,
    NotFound = 2,
    Forbidden = 3
}
