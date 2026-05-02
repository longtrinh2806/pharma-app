using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Document.Domain.Entities;

namespace Pharma.Document.Infrastructure.Persistence.Configurations;

public class DrugClassConfiguration : IEntityTypeConfiguration<DrugClass>
{
    public void Configure(EntityTypeBuilder<DrugClass> builder)
    {
        builder.HasKey(x => x.DrugClassId);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.Name).IsUnique();

        builder.HasData(
            new DrugClass { DrugClassId = 1,  Name = "ACE Inhibitors" },
            new DrugClass { DrugClassId = 2,  Name = "Analgesics" },
            new DrugClass { DrugClassId = 3,  Name = "Antacids" },
            new DrugClass { DrugClassId = 4,  Name = "Antibiotics" },
            new DrugClass { DrugClassId = 5,  Name = "Anticoagulants" },
            new DrugClass { DrugClassId = 6,  Name = "Anticonvulsants" },
            new DrugClass { DrugClassId = 7,  Name = "Antidepressants" },
            new DrugClass { DrugClassId = 8,  Name = "Antidiabetics" },
            new DrugClass { DrugClassId = 9,  Name = "Antifungals" },
            new DrugClass { DrugClassId = 10, Name = "Antihistamines" },
            new DrugClass { DrugClassId = 11, Name = "Antihypertensives" },
            new DrugClass { DrugClassId = 12, Name = "Antipsychotics" },
            new DrugClass { DrugClassId = 13, Name = "Antivirals" },
            new DrugClass { DrugClassId = 14, Name = "Beta Blockers" },
            new DrugClass { DrugClassId = 15, Name = "Calcium Channel Blockers" },
            new DrugClass { DrugClassId = 16, Name = "Corticosteroids" },
            new DrugClass { DrugClassId = 17, Name = "Diuretics" },
            new DrugClass { DrugClassId = 18, Name = "Hormones" },
            new DrugClass { DrugClassId = 19, Name = "Immunosuppressants" },
            new DrugClass { DrugClassId = 20, Name = "NSAIDs" },
            new DrugClass { DrugClassId = 21, Name = "Opioids" },
            new DrugClass { DrugClassId = 22, Name = "Proton Pump Inhibitors" },
            new DrugClass { DrugClassId = 23, Name = "Statins" },
            new DrugClass { DrugClassId = 24, Name = "Thyroid Drugs" },
            new DrugClass { DrugClassId = 25, Name = "Vitamins & Supplements" }
        );
    }
}
