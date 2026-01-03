namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;

public class TwoFactorSetupCacheDto
{
    public required string EncryptedSecretKey { get; set; }
    public required List<string> HashedBackupCodes { get; set; }
    public required string Email { get; set; }
    public DateTime CreatedAt { get; set; }
}