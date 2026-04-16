using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Common.Abstractions;
using Pharma.SharedKernel.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;

public static class Initialize2FaSetup
{
    public record Initialize2FaSetupCommand : IRequest<OperationResult<InitializeSetupResponse>>;

    internal sealed class Handler(
        IHasher hasher,
        ILogger<Handler> logger,
        ICurrentUser currentUser,
        ITotpService totpService,
        ICachingService cachingService,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Initialize2FaSetupCommand, OperationResult<InitializeSetupResponse>>
    {
        public async Task<OperationResult<InitializeSetupResponse>> Handle(Initialize2FaSetupCommand request,
            CancellationToken cancellationToken)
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
                var qrCodeUrl = totpService.GenerateQrCodeUrl(currentUser.UserEmail!, secretKey);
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