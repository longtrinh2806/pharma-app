using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", Constants.IdentityDatabaseSchema);
        
        builder.HasKey(u => u.UserId);
        
        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);
    }
}