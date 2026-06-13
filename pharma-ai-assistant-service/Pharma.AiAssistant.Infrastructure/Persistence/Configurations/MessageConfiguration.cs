using Microsoft.EntityFrameworkCore;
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

        builder.Property(m => m.Model).HasMaxLength(100);
    }
}
