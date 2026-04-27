using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Features.LoginHistories.DTOs;

public class LoginHistoryDto
{
    public Ulid AuditLogId { get; set; }

    public string? IpAddress { get; set; }

    public bool IsSuccess { get; set; }

    public string? Location { get; set; }

    public DateTime CreatedAt { get; set; }

    public DeviceInfo? DeviceInfo { get; set; }
}