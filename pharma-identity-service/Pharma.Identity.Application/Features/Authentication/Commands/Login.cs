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

public static class Login
{
    public record Command(string Email, string Password) : IRequest<OperationResult<LoginResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .WithMessage("Email is required")
                .EmailAddress()
                .WithMessage("Email format is invalid");

            RuleFor(x => x.Password)
                .NotEmpty()
                .WithMessage("Password is required");
        }
    }

    internal sealed class Handler(
        IHasher hasher,
        IPublisher publisher,
        ILogger<Handler> logger,
        ICachingService cachingService,
        IJwtTokenService jwtTokenService,
        IGenericRepository<User> userRepository,
        IJwtTokenConfiguration jwtTokenConfiguration
    ) : IRequestHandler<Command, OperationResult<LoginResponse>>
    {
        public async Task<OperationResult<LoginResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var user = await userRepository.GetFirstOrDefaultAsync(
                user => user.Email == request.Email,
                cancellationToken: cancellationToken
            );

            if (user is null)
            {
                return OperationResult.BadRequest("Invalid email or password");
            }

            if (user.IsAccountLocked)
            {
                return OperationResult.BadRequest("Account is locked");
            }

            if (!hasher.IsValueValid(request.Password, user.Password))
            {
                return await HandleFailedLoginAsync(user, cancellationToken);
            }

            if (user.IsTwoFactorEnabled)
            {
                return await HandleTwoFactorRequiredAsync(user, cancellationToken);
            }

            return await HandleSuccessfulLoginAsync(user, cancellationToken);
        }

        #region Private methods

        private async Task<OperationResult<LoginResponse>> HandleTwoFactorRequiredAsync(
            User user, CancellationToken cancellationToken)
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

        private async Task<OperationResult<LoginResponse>> HandleSuccessfulLoginAsync(
            User user, CancellationToken cancellationToken)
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

        private async Task<OperationResult<LoginResponse>> HandleFailedLoginAsync(
            User user, CancellationToken cancellationToken)
        {
            user.RecordFailedAttempt();
            await userRepository.UpdateAsync(user, cancellationToken);

            var errors = new Dictionary<string, string?>
            {
                {
                    "message", user.RemainingLoginAttempts > 0
                        ? "Invalid email or password"
                        : "Account is locked due to too many failed login attempts."
                },
                { "remainingAttempts", user.RemainingLoginAttempts.ToString() }
            };

            return OperationResult.BadRequest(errors);
        }

        #endregion
    }
}
