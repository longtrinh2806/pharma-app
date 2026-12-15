namespace Pharma.Identity.Application.Services;

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo?> ValidateAsync(string credential, CancellationToken cancellationToken = default);
}

public record GoogleUserInfo(string Subject, string Email, bool EmailVerified, string? GivenName, string? FamilyName);