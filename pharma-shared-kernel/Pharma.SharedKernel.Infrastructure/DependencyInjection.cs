using Microsoft.Extensions.DependencyInjection;
using Pharma.SharedKernel.Application.Common.Abstractions;
using Pharma.SharedKernel.Infrastructure.Persistence;
using Pharma.SharedKernel.Infrastructure.Repositories;

namespace Pharma.SharedKernel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        return services;
    }
}