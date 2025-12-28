using FluentValidation;
using MediatR;
using Pharma.Identity.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;

public static class Verify2FaSetup
{
    public record Verify2FaSetupCommand(string Totp) : IRequest<OperationResult>;

    internal sealed class Verify2FaSetupValidator : AbstractValidator<Verify2FaSetupCommand>
    {
        public Verify2FaSetupValidator()
        {
            RuleFor(x => x.Totp)
                .NotEmpty()
                .WithMessage("TOTP code is required")
                .Length(6)
                .WithMessage("TOTP code must be 6 digits");
        }
    }
    
    internal sealed class Verify2FaSetupHandler() : IRequestHandler<Verify2FaSetupCommand, OperationResult>
    {
        public async Task<OperationResult> Handle(Verify2FaSetupCommand request,
            CancellationToken cancellationToken)
        {
            // Implementation for verifying the TOTP code goes here.

            return OperationResult.Ok();
        }
    }
}