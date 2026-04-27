using MediatR;
using Pharma.Identity.Application.Features.LoginHistories.DTOs;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.Models;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.LoginHistories.Queries;

public static class GetUserLoginHistories
{
    public record Query(int PageNumber, int PageSize) : IRequest<OperationResult<Pagination<LoginHistoryDto>>>;

    internal sealed class Handler(
        ICurrentUser currentUser,
        IReadOnlyRepository<AuditLog> auditLogRepository
    ) : IRequestHandler<Query, OperationResult<Pagination<LoginHistoryDto>>>
    {
        public async Task<OperationResult<Pagination<LoginHistoryDto>>> Handle(
            Query request,
            CancellationToken cancellationToken
        )
        {
            var loginHistories = await auditLogRepository.FindAsync(
                predicate: auditLog => auditLog.UserId == currentUser.UserId,
                include: null,
                orderBy: auditLog => auditLog.OrderByDescending(log => log.CreatedAt),
                selector: auditLog => new LoginHistoryDto
                {
                    AuditLogId = auditLog.AuditLogId,
                    IpAddress = auditLog.IpAddress,
                    Location = auditLog.Location,
                    IsSuccess = auditLog.IsSuccess,
                    CreatedAt = auditLog.CreatedAt,
                    DeviceInfo = auditLog.DeviceInfo,
                },
                pageNumber: request.PageNumber,
                pageSize: request.PageSize,
                cancellationToken
            );

            return OperationResult.Ok(loginHistories);
        }
    }
}