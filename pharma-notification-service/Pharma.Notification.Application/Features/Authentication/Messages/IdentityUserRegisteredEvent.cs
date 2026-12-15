using MassTransit;

namespace Pharma.Notification.Application.Features.Authentication.Messages;

[MessageUrn("IdentityUserRegisteredEvent")]
public record IdentityUserRegisteredEvent(string Email, string Otp);
