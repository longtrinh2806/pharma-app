using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Features.Authentication.Services;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class LoginWithGoogle
{
    public record Command(string Credential) : IRequest<OperationResult<GoogleLoginResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Credential)
                .NotEmpty()
                .WithMessage("Google credential is required");
        }
    }

    internal sealed class Handler(
        ILogger<Handler> logger,
        ICachingService cachingService,
        IGoogleTokenValidator googleTokenValidator,
        ILoginResponseFactory loginResponseFactory,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Command, OperationResult<GoogleLoginResponse>>
    {
        public async Task<OperationResult<GoogleLoginResponse>> Handle(Command request,
            CancellationToken cancellationToken)
        {
            var googleUser = await googleTokenValidator.ValidateAsync(request.Credential, cancellationToken);

            if (googleUser is null)
            {
                return OperationResult.BadRequest("Invalid Google token");
            }

            if (!googleUser.EmailVerified)
            {
                return OperationResult.BadRequest("Google email not verified");
            }

            var user = await userRepository.GetFirstOrDefaultAsync(u => u.ExternalId == googleUser.Subject,
                           cancellationToken) ??
                       await userRepository.GetFirstOrDefaultAsync(u => u.Email == googleUser.Email, cancellationToken);

            if (user is null)
            {
                return await StartPasswordSetupAsync(googleUser, cancellationToken);
            }

            // Auto-link a pre-existing Local account to this Google identity.
            // Guard on ExternalId == null so an already-linked account can't be re-pointed.
            if (user.ExternalId is null)
            {
                user.ExternalId = googleUser.Subject;
                await userRepository.UpdateAsync(user, cancellationToken);
            }

            if (user.IsAccountLocked)
            {
                return OperationResult.BadRequest("Account is locked");
            }

            var loginResult = user.IsTwoFactorEnabled
                ? await loginResponseFactory.RequireTwoFactorAsync(user, cancellationToken)
                : await loginResponseFactory.IssueTokensAsync(user, cancellationToken);

            return MapToGoogleResponse(loginResult);
        }

        #region Private methods

        private async Task<OperationResult<GoogleLoginResponse>> StartPasswordSetupAsync(
            GoogleUserInfo googleUser,
            CancellationToken cancellationToken
        )
        {
            var setupToken = Guid.NewGuid().ToString("N");
            var session = new GoogleSignupSessionDto(googleUser.Email, googleUser.Subject, googleUser.GivenName,
                googleUser.FamilyName);

            try
            {
                await cachingService.SetAsync(
                    key: Constant.CacheKeys.GoogleSignupSession(setupToken),
                    value: session,
                    expiration: TimeSpan.FromMinutes(Constant.CacheExpiration.GoogleSignupSessionMinutes),
                    cancellationToken: cancellationToken
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to cache Google signup session");
                return OperationResult.BadRequest("Failed to initiate Google sign-up");
            }

            return OperationResult.Ok(new GoogleLoginResponse(
                RequiresPasswordSetup: true,
                SetupToken: setupToken,
                RequiresTwoFactor: false,
                AccessToken: null,
                RefreshToken: null,
                TwoFactorToken: null)
            );
        }

        private static OperationResult<GoogleLoginResponse> MapToGoogleResponse(OperationResult<LoginResponse> loginResult)
        {
            if (!loginResult.IsSuccess)
            {
                var failure = OperationResult.Status(loginResult.StatusCode);
                failure.Errors = loginResult.Errors;
                return failure;
            }

            var value = loginResult.Value!;

            return OperationResult.Ok(new GoogleLoginResponse(
                RequiresPasswordSetup: false,
                SetupToken: null,
                RequiresTwoFactor: value.RequiresTwoFactor,
                AccessToken: value.AccessToken,
                RefreshToken: value.RefreshToken,
                TwoFactorToken: value.TwoFactorToken)
            );
        }

        #endregion
    }
}