using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.AiAssistant.Application;
using Pharma.AiAssistant.Domain.Entities;

namespace Pharma.AiAssistant.Infrastructure.Persistence.Configurations;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversation", Constant.AiAssistantDatabaseSchema);

        builder.HasKey(c => c.ConversationId);

        builder.Property(c => c.Title).HasMaxLength(200);

        builder.Property(c => c.SummarizedUpToCount).HasDefaultValue(0);
    }
}
