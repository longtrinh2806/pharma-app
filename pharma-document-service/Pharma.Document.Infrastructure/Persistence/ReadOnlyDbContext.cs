using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pharma.Document.Application;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.Document.Infrastructure.Persistence;

public class ReadOnlyDbContext(DbContextOptions<ReadOnlyDbContext> options) : DbContext(options), IReadOnlyDbContext
{
    public DbSet<DrugDocument> DocumentRecords { get; init; }
    public DbSet<DrugClass> DrugClasses { get; init; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Constant.DocumentDatabaseSchema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReadOnlyDbContext).Assembly);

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
