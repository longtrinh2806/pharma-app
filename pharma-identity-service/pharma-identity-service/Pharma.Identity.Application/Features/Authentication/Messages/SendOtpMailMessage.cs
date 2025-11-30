namespace Pharma.Identity.Application.Features.Authentication.Messages;

public record SendOtpMailMessage(string Email, string Otp);