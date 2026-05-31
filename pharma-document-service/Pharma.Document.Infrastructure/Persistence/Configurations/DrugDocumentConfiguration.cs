using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Document.Application;
using Pharma.Document.Domain.Entities;

namespace Pharma.Document.Infrastructure.Persistence.Configurations;

public class DrugDocumentConfiguration : IEntityTypeConfiguration<DrugDocument>
{
    public void Configure(EntityTypeBuilder<DrugDocument> builder)
    {
        builder.ToTable("drug_document", Constant.DocumentDatabaseSchema);

        builder.HasKey(x => x.DocumentId);
        builder.Property(x => x.DocumentId)
            .HasDefaultValueSql("uuidv7()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.FileName).IsRequired().HasMaxLength(500);
        builder.Property(x => x.DrugName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.StorageKey).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(x => x.DrugClass)
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.DrugClassId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
