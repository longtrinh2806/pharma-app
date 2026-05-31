using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Document.Application;
using Pharma.Document.Domain.Entities;

namespace Pharma.Document.Infrastructure.Persistence.Configurations;

public class DrugClassConfiguration : IEntityTypeConfiguration<DrugClass>
{
    public void Configure(EntityTypeBuilder<DrugClass> builder)
    {
        builder.ToTable("drug_class", Constant.DocumentDatabaseSchema);

        builder.HasKey(x => x.DrugClassId);
        builder.Property(x => x.DrugClassId)
            .HasDefaultValueSql("uuidv7()")
            .ValueGeneratedOnAdd();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
