using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.AiAssistant.Application;
using Pharma.AiAssistant.Domain.Entities;

namespace Pharma.AiAssistant.Infrastructure.Persistence.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("message", Constant.AiAssistantDatabaseSchema);

        builder.HasKey(m => m.MessageId);

        builder.Property(m => m.Role).IsRequired().HasMaxLength(20);

        builder.Property(m => m.Content).IsRequired();

        builder.Property(m => m.ToolCalls)
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonSerializerOptions.Web),
                v => JsonSerializer.Deserialize<List<ToolCall>>(v, JsonSerializerOptions.Web),
                new ValueComparer<List<ToolCall>?>(
                    (a, b) => ReferenceEquals(a, b),
                    v => v == null ? 0 : v.GetHashCode(),
                    v => v));

        builder.Property(m => m.Model).HasMaxLength(100);
    }
}
