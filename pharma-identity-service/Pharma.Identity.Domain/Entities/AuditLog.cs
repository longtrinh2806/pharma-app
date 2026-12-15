using Pharma.SharedKernel.Domain;

namespace Pharma.Identity.Domain.Entities;

public class AuditLog : AuditableEntity
{
    public Ulid AuditLogId { get; set; }

    public Ulid UserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? IpAddress { get; set; }

    public string? Location { get; set; }

    public bool IsSuccess { get; set; }

    public DeviceInfo? DeviceInfo { get; set; }
}