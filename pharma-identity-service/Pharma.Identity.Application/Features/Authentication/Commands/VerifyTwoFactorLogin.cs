using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class VerifyTwoFactorLogin
{
    public record Command(string TwoFactorToken, string Code) : IRequest<OperationResult<LoginResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.TwoFactorToken)
                .NotEmpty()
                .WithMessage("Two-factor token is required");

            RuleFor(x => x.Code)
                .NotEmpty()
                .WithMessage("Verification code is required");
        }
    }

    internal sealed class Handler(
        IHasher hasher,
        IPublisher publisher,
        ILogger<Handler> logger,
        ITotpService totpService,
        ICachingService cachingService,
        IJwtTokenService jwtTokenService,
        IGenericRepository<User> userRepository,
        IJwtTokenConfiguration jwtTokenConfiguration
    ) : IRequestHandler<Command, OperationResult<LoginResponse>>
    {
        public async Task<OperationResult<LoginResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var cacheKey = Constant.CacheKeys.TwoFactorLoginSession(request.TwoFactorToken);
            var session = await cachingService.GetAsync<TwoFactorLoginSessionDto>(cacheKey, cancellationToken);

            if (session is null)
            {
                return OperationResult.BadRequest("Two-factor session expired or invalid. Please log in again.");
            }

            var user = await userRepository.GetFirstOrDefaultAsync(
                u => u.UserId == session.UserId,
                cancellationToken
            );

            if (user is null)
            {
                return OperationResult.NotFound("User not found.");
            }

            if (user.IsAccountLocked)
            {
                return OperationResult.BadRequest("Account is locked.");
            }

            var isVerified = await TryVerifyCodeAsync(user, request.Code, cancellationToken);

            if (!isVerified)
            {
                return OperationResult.BadRequest("Invalid verification code.");
            }

            await cachingService.RemoveAsync(cacheKey, cancellationToken);

            return await IssueTokensAsync(user, cancellationToken);
        }

        #region Private methods

        private async Task<bool> TryVerifyCodeAsync(User user, string code, CancellationToken cancellationToken)
        {
            // Try TOTP first
            if (user.TotpSecretEncrypted is not null)
            {
                var secretKey = await totpService.DecryptSecretKeyAsync(user.TotpSecretEncrypted, cancellationToken);

                if (totpService.ValidateTotp(secretKey, code))
                {
                    return true;
                }
            }

            // Fall back to backup codes
            return await TryConsumeBackupCodeAsync(user, code, cancellationToken);
        }

        private async Task<bool> TryConsumeBackupCodeAsync(User user, string code, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(user.HashedBackupCodes))
            {
                return false;
            }

            List<string> hashedCodes;
            try
            {
                hashedCodes = JsonSerializer.Deserialize<List<string>>(user.HashedBackupCodes) ?? [];
            }
            catch
            {
                return false;
            }

            var matchedHash = hashedCodes.FirstOrDefault(hashCode => hasher.IsValueValid(code, hashCode));
            if (matchedHash is null)
            {
                return false;
            }

            hashedCodes.Remove(matchedHash);
            user.HashedBackupCodes = JsonSerializer.Serialize(hashedCodes);

            await userRepository.UpdateAsync(user, cancellationToken);

            return true;
        }

        private async Task<OperationResult<LoginResponse>> IssueTokensAsync(User user,
            CancellationToken cancellationToken)
        {
            var jti = Guid.NewGuid().ToString("N");
            var refreshToken = jwtTokenService.GenerateRefreshToken(user.UserId, user.Email, jti);
            var accessToken = jwtTokenService.GenerateAccessToken(user.UserId, user.Email);

            try
            {
                await cachingService.SetAsync(
                    key: Constant.CacheKeys.RefreshToken(user.UserId, jti),
                    value: refreshToken,
                    expiration: TimeSpan.FromDays(jwtTokenConfiguration.RefreshTokenExpirationDays),
                    cancellationToken: cancellationToken
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to cache refresh token for user {UserId}", user.UserId);
            }

            user.RecordSuccessfulLogin();
            await userRepository.UpdateAsync(user, cancellationToken);
            await publisher.Publish(new UserLoggedInSucceededEvent(user.UserId), cancellationToken);

            return OperationResult.Ok(new LoginResponse(
                RequiresTwoFactor: false,
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                TwoFactorToken: null)
            );
        }

        #endregion
    }
}