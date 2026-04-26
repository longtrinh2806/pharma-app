using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Identity.Application;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_log", Constant.IdentityDatabaseSchema);

        builder.HasKey(u => u.AuditLogId);

        builder.Property(u => u.AuditLogId)
            .HasConversion(
                convertToProviderExpression: auditLogId => auditLogId.ToString(),
                convertFromProviderExpression: auditLogId => Ulid.Parse(auditLogId)
            )
            .HasMaxLength(26);

        builder.Property(x => x.IpAddress)
            .HasMaxLength(45);

        builder.Property(x => x.DeviceInfo)
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonOptions),
                v => JsonSerializer.Deserialize<DeviceInfo>(v, JsonOptions)!
            );
    }
}