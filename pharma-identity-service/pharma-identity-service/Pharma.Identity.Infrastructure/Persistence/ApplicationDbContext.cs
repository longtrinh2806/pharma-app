using Microsoft.EntityFrameworkCore;
using Pharma.Identity.Domain.Entities;
using Pharma.Identity.Infrastructure.Persistence.Configurations;

namespace Pharma.Identity.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; init; }

    public DbSet<UserDevice> UserDevices { get; init; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new UserDeviceConfiguration());
    }
}