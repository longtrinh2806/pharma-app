namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;

public class InitializeSetupResponse
{
    public required string SecretKey { get; set; }

    public required string QrCodeUrl { get; set; }

    public required List<string> BackupCodes { get; set; }
}