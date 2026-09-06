using FluentValidation;
using MediatR;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Features.Authentication.Services;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.Identity.Domain.Enums;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class CompleteGoogleSignup
{
    public record Command(string SetupToken, string Password, string ConfirmPassword) : IRequest<OperationResult<LoginResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.SetupToken)
                .NotEmpty()
                .WithMessage("Setup token is required");

            RuleFor(x => x.Password)
                .NotEmpty()
                .WithMessage("Password is required")
                .MinimumLength(12)
                .WithMessage("Password must be at least 12 characters");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty()
                .WithMessage("Confirm password is required")
                .Equal(x => x.Password)
                .WithMessage("Passwords do not match");
        }
    }

    internal sealed class Handler(
        IHasher hasher,
        ICachingService cachingService,
        ILoginResponseFactory loginResponseFactory,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Command, OperationResult<LoginResponse>>
    {
        public async Task<OperationResult<LoginResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var cacheKey = Constant.CacheKeys.GoogleSignupSession(request.SetupToken);
            var session = await cachingService.GetAsync<GoogleSignupSessionDto>(cacheKey, cancellationToken);

            if (session is null)
            {
                return OperationResult.BadRequest("Signup session expired. Please sign in with Google again.");
            }

            var alreadyExists = await userRepository.AnyAsync(
                u => u.Email == session.Email || u.ExternalId == session.ExternalId,
                cancellationToken
            );

            if (alreadyExists)
            {
                await cachingService.RemoveAsync(cacheKey, cancellationToken);
                return OperationResult.BadRequest("Account already exists");
            }

            var user = new User
            {
                UserId = Ulid.NewUlid(),
                Email = session.Email,
                Password = hasher.HashValue(request.Password),
                FirstName = session.FirstName,
                LastName = session.LastName,
                AuthProvider = AuthProvider.Google,
                ExternalId = session.ExternalId,
                IsEmailVerified = true
            };

            await userRepository.AddAsync(user, cancellationToken);
            await cachingService.RemoveAsync(cacheKey, cancellationToken);

            return await loginResponseFactory.IssueTokensAsync(user, cancellationToken);
        }
    }
}