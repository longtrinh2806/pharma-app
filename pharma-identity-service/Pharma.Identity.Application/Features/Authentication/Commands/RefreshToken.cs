using System.Security.Claims;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class RefreshToken
{
    public record Command(string RefreshToken) : IRequest<OperationResult<LoginResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty()
                .WithMessage("Refresh token is required");
        }
    }

    internal sealed class Handler(
        ICachingService cachingService,
        IJwtTokenService jwtTokenService,
        IJwtTokenConfiguration jwtTokenConfiguration,
        ILogger<Handler> logger
    ) : IRequestHandler<Command, OperationResult<LoginResponse>>
    {
        public async Task<OperationResult<LoginResponse>> Handle(Command request,
            CancellationToken cancellationToken)
        {
            // Step 1: Validate JWT signature and structure
            var principal = jwtTokenService.ValidateRefreshToken(request.RefreshToken);
            if (principal is null)
            {
                return OperationResult.Unauthorized("Invalid refresh token");
            }

            // Step 2: Extract and validate user claims
            var claimsValidationResult = ExtractAndValidateClaims(principal);
            if (!claimsValidationResult.IsSuccess)
            {
                return claimsValidationResult.Error!;
            }

            var (userId, email, oldJti) = claimsValidationResult.Value;

            // Step 3: Verify token exists in cache
            var cacheValidationResult = await ValidateTokenInCache(userId, oldJti, request.RefreshToken, cancellationToken);
            if (!cacheValidationResult.IsSuccess)
            {
                return cacheValidationResult.Error!;
            }

            // Step 5: Invalidate old refresh token
            var invalidationResult = await InvalidateOldRefreshToken(userId, oldJti, cancellationToken);
            if (!invalidationResult.IsSuccess)
            {
                return invalidationResult.Error!;
            }

            var expirationTimeSpan = TimeSpan.FromDays(jwtTokenConfiguration.RefreshTokenExpirationDays);

            // Step 6: Generate new tokens
            var newJti = Guid.NewGuid().ToString("N");
            var newAccessToken = jwtTokenService.GenerateAccessToken(userId, email);
            var newRefreshToken = jwtTokenService.GenerateRefreshToken(
                userId: userId,
                email: email,
                jti: newJti,
                expiration: expirationTimeSpan
            );

            // Step 7: Store new refresh token in cache
            var storeResult = await StoreNewRefreshToken(userId, newJti, newRefreshToken, expirationTimeSpan, cancellationToken);
            if (!storeResult.IsSuccess)
            {
                return storeResult.Error!;
            }

            logger.LogInformation(
                "Successfully refreshed tokens for user {UserId} with remaining TTL {RemainingMinutes:F2} minutes",
                userId, expirationTimeSpan.TotalMinutes);

            return OperationResult.Ok(new LoginResponse(
                RequiresTwoFactor: false,
                AccessToken: newAccessToken,
                RefreshToken: newRefreshToken,
                TwoFactorToken: null
            ));
        }

        #region Private Methods

        private static (
            bool IsSuccess,
            (Ulid UserId, string Email, string Jti) Value,
            OperationResult<LoginResponse>? Error) ExtractAndValidateClaims(ClaimsPrincipal principal)
        {
            var userIdClaim = principal.Claims.FirstOrDefault(c => c.Type == "userId");
            var emailClaim = principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var jtiClaim = principal.Claims.FirstOrDefault(c => c.Type == "jti")?.Value;

            if (userIdClaim is null || !Ulid.TryParse(userIdClaim.Value, out var userId) ||
                string.IsNullOrEmpty(emailClaim) || string.IsNullOrEmpty(jtiClaim))
            {
                return (false, default, OperationResult.Unauthorized("Invalid token claims"));
            }

            return (true, (userId, emailClaim, jtiClaim), null);
        }

        private async Task<(bool IsSuccess, OperationResult<LoginResponse>? Error)> ValidateTokenInCache(
            Ulid userId,
            string jti,
            string requestToken,
            CancellationToken cancellationToken)
        {
            var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(userId, jti);

            try
            {
                var cachedRefreshToken = await cachingService.GetAsync<string>(refreshTokenCacheKey, cancellationToken);

                if (!string.IsNullOrEmpty(cachedRefreshToken) && cachedRefreshToken == requestToken)
                {
                    return (true, null);
                }

                logger.LogWarning("Refresh token mismatch or not found for user {UserId}", userId);
                return (false, OperationResult.Unauthorized("Invalid or expired refresh token"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to retrieve refresh token from cache for user {UserId}", userId);
                return (false, OperationResult.BadRequest("Failed to validate refresh token"));
            }
        }

        private async Task<(bool IsSuccess, OperationResult<LoginResponse>? Error)> InvalidateOldRefreshToken(
            Ulid userId,
            string jti,
            CancellationToken cancellationToken)
        {
            var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(userId, jti);

            try
            {
                await cachingService.RemoveAsync(refreshTokenCacheKey, cancellationToken);
                logger.LogInformation("Invalidated old refresh token for user {UserId}", userId);
                return (true, null);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to remove old refresh token for user {UserId}", userId);
                return (false, OperationResult.BadRequest("Failed to process refresh token"));
            }
        }

        private async Task<(bool IsSuccess, OperationResult<LoginResponse>? Error)> StoreNewRefreshToken(
            Ulid userId,
            string jti,
            string newRefreshToken,
            TimeSpan remainingTtl,
            CancellationToken cancellationToken)
        {
            var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(userId, jti);

            try
            {
                await cachingService.SetAsync(
                    key: refreshTokenCacheKey,
                    value: newRefreshToken,
                    expiration: remainingTtl,
                    cancellationToken: cancellationToken
                );
                return (true, null);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to store new refresh token for user {UserId}", userId);
                return (false, OperationResult.BadRequest("Failed to refresh token. Please login again."));
            }
        }

        #endregion
    }
}