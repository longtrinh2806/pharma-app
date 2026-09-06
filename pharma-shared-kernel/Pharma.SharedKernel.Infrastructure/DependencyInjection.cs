using Microsoft.Extensions.DependencyInjection;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Infrastructure.Persistence;
using Pharma.SharedKernel.Infrastructure.Persistence.Interceptors;
using Pharma.SharedKernel.Infrastructure.Repositories;
using Pharma.SharedKernel.Infrastructure.Services;

namespace Pharma.SharedKernel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Shared Services
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<ICachingService, RedisCachingService>();
        services.AddScoped<IEncryptionService, EncryptionService>();

        services.AddHttpContextAccessor();

        return services;
    }

    public static IServiceCollection AddSharedEmbedding(this IServiceCollection services)
    {
        services.AddSingleton<IEmbeddingService, EmbeddingService>();

        return services;
    }
}