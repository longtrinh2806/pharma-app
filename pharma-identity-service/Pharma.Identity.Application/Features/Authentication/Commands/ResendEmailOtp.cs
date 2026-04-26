using FluentValidation;
using MassTransit;
using MediatR;
using Pharma.Identity.Application.Features.Authentication.Messages;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class ResendEmailOtp
{
    public record Command(string Email) : IRequest<OperationResult>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .WithMessage("Email is required")
                .EmailAddress()
                .WithMessage("Email format is invalid");
        }
    }

    internal sealed class Handler(
        ICachingService cachingService,
        IGenericRepository<User> userRepository,
        IEmailOtpService emailOtpService,
        IPublishEndpoint publishEndpoint
    ) : IRequestHandler<Command, OperationResult>
    {
        public async Task<OperationResult> Handle(Command request, CancellationToken cancellationToken)
        {
            var isUserExist = await userRepository.AnyAsync(
                predicate: user => user.Email == request.Email,
                cancellationToken: cancellationToken
            );

            if (isUserExist)
            {
                return OperationResult.BadRequest("Email already registered");
            }

            var cachedUserKey = Constant.CacheKeys.PendingUser(request.Email);
            var cachedUser = await cachingService.GetAsync<User>(cachedUserKey, cancellationToken);

            if (cachedUser is null)
            {
                return OperationResult.BadRequest(
                    "No pending registration found for this email, please register again");
            }

            await cachingService.SetAsync(
                key: cachedUserKey,
                value: cachedUser,
                expiration: TimeSpan.FromMinutes(Constant.CacheExpiration.PendingUserMinutes),
                cancellationToken: cancellationToken
            );

            var otp = await emailOtpService.GenerateEmailOtpAsync(
                email: request.Email,
                expiration: TimeSpan.FromMinutes(Constant.CacheExpiration.EmailOtpMinutes),
                cancellationToken: cancellationToken
            );

            await publishEndpoint.Publish(
                new IdentityUserRegisteredEvent(request.Email, otp),
                context => { context.TimeToLive = TimeSpan.FromMinutes(Constant.CacheExpiration.EmailOtpMinutes); },
                cancellationToken
            );

            return OperationResult.Ok();
        }
    }
}