namespace Pharma.Identity.Application.Features.TwoFactor.DTOs;

public class InitializeSetupResponse
{
    public required string QrCodeImageBase64 { get; set; }

    public required List<string> BackupCodes { get; set; }
}