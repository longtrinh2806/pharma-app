using FluentValidation;
using MassTransit;
using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.Authentication.Messages;
using Pharma.SharedKernel.Application.Common.OperationResult;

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
        IEmailOtpService emailOtpService,
        IPublishEndpoint publishEndpoint
    ) : IRequestHandler<Command, OperationResult>
    {
        public async Task<OperationResult> Handle(Command request, CancellationToken cancellationToken)
        {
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