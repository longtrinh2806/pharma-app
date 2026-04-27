using MediatR;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.Identity.Application.Features.Authentication.DomainEventHandlers;

public class UserLoggedInSucceededEventHandler(
    IClientInfoService clientInfoService,
    IGeoLocationService geoLocationService,
    IGenericRepository<AuditLog> auditLogRepository
) : INotificationHandler<UserLoggedInSucceededEvent>
{
    public async Task Handle(UserLoggedInSucceededEvent notification, CancellationToken cancellationToken)
    {
        var ipAddress = clientInfoService.GetClientIpAddress();
        var deviceInfo = clientInfoService.GetClientUserAgent();
        var location = geoLocationService.GetLocation(ipAddress);

        var auditLog = new AuditLog
        {
            AuditLogId = Ulid.NewUlid(),
            UserId = notification.UserId,
            Action = nameof(LoginAction.LoginSuccessfully),
            IpAddress = ipAddress,
            Location = location,
            IsSuccess = true,
            DeviceInfo = deviceInfo
        };

        await auditLogRepository.AddAsync(auditLog, cancellationToken);
    }
}