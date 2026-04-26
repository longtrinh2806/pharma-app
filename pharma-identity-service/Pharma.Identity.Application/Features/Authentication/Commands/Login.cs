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
                .WithMessage("Password is required")
                .MinimumLength(12)
                .WithMessage("Password must be at least 12 characters");
        }
    }

    internal sealed class Handler(
        IHasher hasher,
        IMediator mediator,
        ILogger<Handler> logger,
        ICachingService cachingService,
        IJwtTokenService jwtTokenService,
        IGenericRepository<User> userRepository,
        IJwtTokenConfiguration jwtTokenConfiguration
    ) : IRequestHandler<Command, OperationResult<LoginResponse>>
    {
        public async Task<OperationResult<LoginResponse>> Handle(Command request,
            CancellationToken cancellationToken)
        {
            var user = await userRepository.GetFirstOrDefaultAsync(
                user => user.Email == request.Email,
                cancellationToken: cancellationToken
            );

            if (user is null || !hasher.IsValueValid(request.Password, user.Password))
            {
                return OperationResult.BadRequest("Invalid email or password");
            }

            if (user.IsAccountLocked)
            {
                return OperationResult.BadRequest("Account is locked");
            }

            var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(user.UserId);
            var refreshToken = jwtTokenService.GenerateRefreshToken(user.UserId, user.Email);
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
                logger.LogError(ex.Message);
            }

            await mediator.Publish(new UserLoggedInEvent(user.UserId, LoginAction.LoginSuccessfully), cancellationToken);

            return OperationResult.Ok(new LoginResponse(
                RequiresTwoFactor: false,
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                TwoFactorToken: null)
            );
        }
    }
}