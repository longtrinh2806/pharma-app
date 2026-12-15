using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pharma.AiAssistant.Domain.Entities;
using Pharma.AiAssistant.Infrastructure.Persistence.Configurations;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.AiAssistant.Infrastructure.Persistence;

public class ReadOnlyDbContext(DbContextOptions<ReadOnlyDbContext> options) : DbContext(options), IReadOnlyDbContext
{
    public DbSet<Conversation> Conversations { get; init; }
    public DbSet<Message> Messages { get; init; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new ConversationConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());

        var ulidConverter = new ValueConverter<Ulid, string>(
            v => v.ToString(),
            v => Ulid.Parse(v)
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var ulidProps = entityType.ClrType
                .GetProperties()
                .Where(p => p.PropertyType == typeof(Ulid));

            foreach (var prop in ulidProps)
            {
                modelBuilder
                    .Entity(entityType.ClrType)
                    .Property(prop.Name)
                    .HasConversion(ulidConverter)
                    .HasMaxLength(26)
                    .HasColumnType("varchar(26)");
            }
        }
    }
}
