using MassTransit;
using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.Messages;

namespace Pharma.Identity.Application.Features.Authentication.DomainEventHandlers;

public class UserRegisteredEventHandler(
    IOtpService otpService,
    ICachingService cachingService,
    ISendEndpointProvider sendEndpointProvider
) : INotificationHandler<UserRegisteredEvent>
{
    private const int UserExpirationInMinutes = 3;

    public async Task Handle(UserRegisteredEvent notification, CancellationToken cancellationToken)
    {
        var otp = await otpService.GenerateOtpAsync(notification.User.Email, cancellationToken);

        var cacheKey = Constant.CacheKeys.PendingUser(notification.User.Email);

        await cachingService.SetAsync(cacheKey, notification.User, TimeSpan.FromMinutes(UserExpirationInMinutes), cancellationToken);

        var sendEndpoint = await sendEndpointProvider.GetSendEndpoint(new Uri(Constant.QueueNames.SendOtpMail));

        await sendEndpoint.Send(new SendOtpMailMessage(notification.User.Email, otp), cancellationToken);
    }
}