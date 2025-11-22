using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharma.Identity.Application.Common.Interfaces;
using Pharma.Identity.Infrastructure.Persistence;
using Pharma.Identity.Infrastructure.Repositories;

namespace Pharma.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        string connectionString,
        string readonlyConnectionString
    )
    {
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        
        services.AddDbContext<ReadOnlyDbContext>(options => options.UseNpgsql(readonlyConnectionString));

        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        return services;
    }
}