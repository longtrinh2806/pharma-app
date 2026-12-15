namespace Pharma.Identity.Application.Services;

public interface ITotpService
{
    string GenerateSecretKey();

    string GenerateQrCodeImageBase64(string userEmail, string secretKey);

    string GenerateTotp(string secretKey);

    bool ValidateTotp(string secretKey, string totpCode);

    List<string> GenerateBackupCodes();

    Task<string> EncryptSecretKeyAsync(string secretKey, CancellationToken cancellationToken = default);

    Task<string> DecryptSecretKeyAsync(string encryptedSecretKey, CancellationToken cancellationToken = default);
}