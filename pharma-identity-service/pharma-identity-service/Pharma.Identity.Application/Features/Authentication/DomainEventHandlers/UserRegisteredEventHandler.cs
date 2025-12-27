using MassTransit;
using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.Messages;

namespace Pharma.Identity.Application.Features.Authentication.DomainEventHandlers;

public class UserRegisteredEventHandler(
    IOtpService otpService,
    ICachingService cachingService,
    IPublishEndpoint publishEndpoint
) : INotificationHandler<UserRegisteredEvent>
{
    private const int UserExpirationInMinutes = 1;

    public async Task Handle(UserRegisteredEvent notification, CancellationToken cancellationToken)
    {
        var otp = await otpService.GenerateOtpAsync(notification.User.Email, cancellationToken);

        var cacheKey = Constant.CacheKeys.PendingUser(notification.User.Email);

        await cachingService.SetAsync(cacheKey, notification.User, TimeSpan.FromMinutes(UserExpirationInMinutes), cancellationToken);

        await publishEndpoint.Publish(
            new SendOtpMailMessage(notification.User.Email, otp),
            context =>
            {
                context.TimeToLive = TimeSpan.FromMinutes(UserExpirationInMinutes);
            },
            cancellationToken
        );
    }
}