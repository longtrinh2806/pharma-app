using MassTransit;

namespace Pharma.Identity.Application.Features.Authentication.Messages;

[MessageUrn("IdentityUserRegisteredEvent")]
public record IdentityUserRegisteredEvent(string Email, string Otp);