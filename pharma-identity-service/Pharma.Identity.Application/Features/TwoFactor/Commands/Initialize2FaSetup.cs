using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Features.TwoFactor.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.TwoFactor.Commands;

public static class Initialize2FaSetup
{
    public record Command : IRequest<OperationResult<InitializeSetupResponse>>;

    internal sealed class Handler(
        IHasher hasher,
        ILogger<Handler> logger,
        ICurrentUser currentUser,
        ITotpService totpService,
        ICachingService cachingService,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Command, OperationResult<InitializeSetupResponse>>
    {
        public async Task<OperationResult<InitializeSetupResponse>> Handle(
            Command request,
            CancellationToken cancellationToken
        )
        {
            try
            {
                var existingUser = await userRepository.GetFirstOrDefaultAsync(
                    user => user.UserId == currentUser.UserId,
                    cancellationToken
                );

                if (existingUser == null)
                {
                    return OperationResult.NotFound("User not found");
                }

                if (existingUser.IsTwoFactorEnabled || !string.IsNullOrEmpty(existingUser.TotpSecretEncrypted))
                {
                    return OperationResult.BadRequest("Two-factor authentication is already enabled");
                }

                var secretKey = totpService.GenerateSecretKey();
                var encryptedSecretKey = await totpService.EncryptSecretKeyAsync(secretKey, cancellationToken);
                var qrCodeImageBase64 = totpService.GenerateQrCodeImageBase64(currentUser.UserEmail!, secretKey);
                var backupCodes = totpService.GenerateBackupCodes();

                var hashedBackupCodes = backupCodes.Select(hasher.HashValue).ToList();

                var setupData = new TwoFactorSetupCacheDto
                {
                    EncryptedSecretKey = encryptedSecretKey,
                    HashedBackupCodes = hashedBackupCodes,
                    Email = currentUser.UserEmail!,
                    CreatedAt = DateTime.UtcNow
                };

                var cacheKey = Constant.CacheKeys.TwoFactorSetup(currentUser.UserId);
                await cachingService.SetAsync(
                    cacheKey,
                    setupData,
                    TimeSpan.FromMinutes(Constant.CacheExpiration.TwoFactorSetupMinutes),
                    cancellationToken
                );

                var response = new InitializeSetupResponse
                {
                    QrCodeImageBase64 = qrCodeImageBase64,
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