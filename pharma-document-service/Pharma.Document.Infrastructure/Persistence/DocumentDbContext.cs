using Microsoft.EntityFrameworkCore;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.Document.Infrastructure.Persistence;

public class DocumentDbContext(DbContextOptions<DocumentDbContext> options) : DbContext(options), IDbContext
{
    public DbSet<DocumentRecord> DocumentRecords => Set<DocumentRecord>();
    public DbSet<DrugClass> DrugClasses => Set<DrugClass>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocumentDbContext).Assembly);
    }
}
