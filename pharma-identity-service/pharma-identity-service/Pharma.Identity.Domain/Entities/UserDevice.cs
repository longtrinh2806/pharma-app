using Pharma.Identity.Domain.Abstractions;

namespace Pharma.Identity.Domain.Entities;

public class UserDevice : AuditableEntity
{
    public Ulid UserDeviceId { get; set; }

    public Ulid UserId { get; set; }
    
    public Ulid DeviceId { get; set; }
    
    public required string DeviceType { get; set; }
    
    public bool IsActive { get; set; }
}