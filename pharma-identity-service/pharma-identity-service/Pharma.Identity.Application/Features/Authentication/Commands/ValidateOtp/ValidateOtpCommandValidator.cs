using FluentValidation;

namespace Pharma.Identity.Application.Features.Authentication.Commands.ValidateOtp;

public class ValidateOtpValidator : AbstractValidator<ValidateOtpCommand>
{
    public ValidateOtpValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required")
            .EmailAddress()
            .WithMessage("Email format is invalid");

        RuleFor(x => x.Otp)
            .NotEmpty()
            .WithMessage("Otp is required")
            .Length(6)
            .WithMessage("Otp must be 6 characters");
    }
}