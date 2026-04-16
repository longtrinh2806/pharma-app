using Microsoft.EntityFrameworkCore;

namespace Pharma.SharedKernel.Application.Interfaces;

public interface IReadOnlyDbContext : IDisposable
{
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
}
