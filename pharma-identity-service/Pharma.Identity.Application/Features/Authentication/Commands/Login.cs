using FluentValidation;
using MediatR;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Features.Authentication.Services;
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
        ILoginResponseFactory loginResponseFactory,
        IGenericRepository<User> userRepository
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
                return await loginResponseFactory.RequireTwoFactorAsync(user, cancellationToken);
            }

            return await loginResponseFactory.IssueTokensAsync(user, cancellationToken);
        }

        #region Private methods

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
