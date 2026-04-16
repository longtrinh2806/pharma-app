using Microsoft.Extensions.DependencyInjection;
using Pharma.SharedKernel.Presentation.ExceptionHandlers;

namespace Pharma.SharedKernel.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedPresentation(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        
        return services;
    }
}
