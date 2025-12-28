using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;

namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;

public static class InitializeSetup
{
    public record InitializeSetupCommand : IRequest<OperationResult<InitializeSetupResponse>>;

    internal sealed class Handler(
        ILogger<Handler> logger,
        ICurrentUser currentUser,
        ITotpService totpService,
        ICachingService cachingService
    ) : IRequestHandler<InitializeSetupCommand, OperationResult<InitializeSetupResponse>>
    {
        

        public async Task<OperationResult<InitializeSetupResponse>> Handle(InitializeSetupCommand request,
            CancellationToken cancellationToken)
        {
            try
            {
                var secretKey = totpService.GenerateSecretKey();
                var encryptedSecretKey = totpService.EncryptSecretKeyAsync(secretKey, cancellationToken);
                var qrCodeUrl = totpService.GenerateQrCodeUrl(currentUser.UserEmail!, secretKey);
                var backupCodes = totpService.GenerateBackupCodes();

                var setupData = new
                {
                    EncryptedSecretKey = encryptedSecretKey,
                    BackupCodes = backupCodes,
                    Email = currentUser.UserEmail,
                    CreatedAt = DateTime.UtcNow
                };

                var cacheKey = Constant.CacheKeys.TwoFactorSetup(currentUser.UserId);

                await cachingService.SetAsync(
                    cacheKey,
                    setupData,
                    TimeSpan.FromMinutes(10),
                    cancellationToken
                );

                var response = new InitializeSetupResponse
                {
                    SecretKey = secretKey,
                    QrCodeUrl = qrCodeUrl,
                    BackupCodes = backupCodes
                };


                return OperationResult.Ok(response);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Error initializing 2FA setup for user {UserId}", currentUser.UserId);

                return OperationResult.BadRequest("Failed to initialize two-factor authentication setup");
            }
        }
    }
}