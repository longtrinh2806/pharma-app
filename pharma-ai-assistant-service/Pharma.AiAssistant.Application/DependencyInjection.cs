using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Pharma.SharedKernel.Application.Behaviors;

namespace Pharma.AiAssistant.Application;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
        });
    }
}
