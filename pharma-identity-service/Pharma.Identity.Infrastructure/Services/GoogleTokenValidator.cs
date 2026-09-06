using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Infrastructure.Configurations;

namespace Pharma.Identity.Infrastructure.Services;

public class GoogleTokenValidator(
    GoogleAuthConfiguration configuration,
    ILogger<GoogleTokenValidator> logger
) : IGoogleTokenValidator
{
    public async Task<GoogleUserInfo?> ValidateAsync(string credential, CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [configuration.ClientId]
            };

            var payload = await GoogleJsonWebSignature.ValidateAsync(credential, settings);

            return new GoogleUserInfo(
                Subject: payload.Subject,
                Email: payload.Email,
                EmailVerified: payload.EmailVerified,
                GivenName: payload.GivenName,
                FamilyName: payload.FamilyName
            );
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning(ex, "Google ID token validation failed");
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error validating Google ID token");
            return null;
        }
    }
}
