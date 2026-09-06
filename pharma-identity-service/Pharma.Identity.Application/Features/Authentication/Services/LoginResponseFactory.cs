using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Services;

public interface ILoginResponseFactory
{
    Task<OperationResult<LoginResponse>> IssueTokensAsync(User user, CancellationToken cancellationToken = default);

    Task<OperationResult<LoginResponse>> RequireTwoFactorAsync(User user, CancellationToken cancellationToken = default);
}

internal sealed class LoginResponseFactory(
    IPublisher publisher,
    ILogger<LoginResponseFactory> logger,
    ICachingService cachingService,
    IJwtTokenService jwtTokenService,
    IGenericRepository<User> userRepository,
    IJwtTokenConfiguration jwtTokenConfiguration
) : ILoginResponseFactory
{
    public async Task<OperationResult<LoginResponse>> IssueTokensAsync(User user,
        CancellationToken cancellationToken = default)
    {
        var jti = Guid.NewGuid().ToString("N");
        var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(user.UserId, jti);
        var refreshToken = jwtTokenService.GenerateRefreshToken(user.UserId, user.Email, jti);
        var accessToken = jwtTokenService.GenerateAccessToken(user.UserId, user.Email);

        try
        {
            await cachingService.SetAsync(
                key: refreshTokenCacheKey,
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

    public async Task<OperationResult<LoginResponse>> RequireTwoFactorAsync(User user,
        CancellationToken cancellationToken = default)
    {
        var twoFactorToken = Guid.NewGuid().ToString("N");
        var session = new TwoFactorLoginSessionDto(user.UserId, user.Email);
        var cacheKey = Constant.CacheKeys.TwoFactorLoginSession(twoFactorToken);

        try
        {
            await cachingService.SetAsync(
                key: cacheKey,
                value: session,
                expiration: TimeSpan.FromMinutes(Constant.CacheExpiration.TwoFactorLoginSessionMinutes),
                cancellationToken: cancellationToken
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to cache two-factor login session for user {UserId}", user.UserId);
            return OperationResult.BadRequest("Failed to initiate two-factor authentication");
        }

        return OperationResult.Ok(new LoginResponse(
            RequiresTwoFactor: true,
            AccessToken: null,
            RefreshToken: null,
            TwoFactorToken: twoFactorToken)
        );
    }
}