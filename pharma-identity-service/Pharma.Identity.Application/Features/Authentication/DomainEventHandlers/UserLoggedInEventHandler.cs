using MediatR;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.Identity.Application.Features.Authentication.DomainEventHandlers;

public class UserLoggedInEventHandler(
    IClientInfoService clientInfoService,
    IGenericRepository<AuditLog> auditLogRepository
) : INotificationHandler<UserLoggedInEvent>
{
    public async Task Handle(UserLoggedInEvent notification, CancellationToken cancellationToken)
    {
        var ipAddress = clientInfoService.GetClientIpAddress();
        var deviceInfo = clientInfoService.GetClientUserAgent();

        var auditLog = new AuditLog
        {
            UserId = notification.UserId,
            Action = notification.LoginAction.ToString(),
            IpAddress = ipAddress,
            IsSuccess = notification.LoginAction == LoginAction.LoginSuccessfully,
            DeviceInfo = deviceInfo
        };
        
        await auditLogRepository.AddAsync(auditLog, cancellationToken);
    }
}