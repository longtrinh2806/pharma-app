using MassTransit;
using Microsoft.Extensions.Logging;
using Pharma.Notification.Application.Features.Authentication.Messages;
using Pharma.Notification.Application.Interfaces;

namespace Pharma.Notification.Application.Features.Authentication.Consumers;

public class IdentityUserRegisteredConsumer(ILogger<IdentityUserRegisteredConsumer> logger, IEmailService emailService) : IConsumer<IdentityUserRegisteredEvent>
{
    public async Task Consume(ConsumeContext<IdentityUserRegisteredEvent> context)
    {
        var message = context.Message;

        logger.LogInformation(
            "Received IdentityUserRegisteredEvent for {Email}",
            message.Email
        );

        await emailService.SendOtpEmailAsync(message.Email, message.Otp);
    }
}
