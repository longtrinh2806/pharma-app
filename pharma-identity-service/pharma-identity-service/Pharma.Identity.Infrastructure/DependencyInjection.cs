using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharma.Identity.Application.Common.Interfaces;
using Pharma.Identity.Infrastructure.Persistence;
using Pharma.Identity.Infrastructure.Persistence.Interceptors;
using Pharma.Identity.Infrastructure.Repositories;
using Pharma.Identity.Infrastructure.Services;

namespace Pharma.Identity.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IServiceCollection services,
        string connectionString,
        string readonlyConnectionString)
    {
        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddDbContext<ReadOnlyDbContext>(options => options.UseNpgsql(readonlyConnectionString));

        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddHttpContextAccessor();
    }
}