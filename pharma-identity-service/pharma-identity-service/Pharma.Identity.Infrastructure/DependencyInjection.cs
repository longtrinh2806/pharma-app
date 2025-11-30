using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Infrastructure.Configurations;
using Pharma.Identity.Infrastructure.Persistence;
using Pharma.Identity.Infrastructure.Persistence.Interceptors;
using Pharma.Identity.Infrastructure.Repositories;
using Pharma.Identity.Infrastructure.Services;
using Serilog;

namespace Pharma.Identity.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")!;
        var readonlyConnectionString = Environment.GetEnvironmentVariable("READONLY_DB_CONNECTION_STRING")!;
        var redisConnectionString = Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING")!;
        var defaultCacheExpirationMinutes = int.TryParse(Environment.GetEnvironmentVariable("DEFAULT_CACHE_EXPIRATION_MINUTES"), out var result) ? result : 15;
        var rabbitMqConnectionString = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION_STRING")!;

        #region Serilog Configuration

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .WriteTo.Console(outputTemplate:
                "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
            .CreateLogger();

        #endregion
        
        #region Caching Configuration

        var cacheConfiguration = new CacheConfiguration
        {
            DefaultExpiration = TimeSpan.FromMinutes(defaultCacheExpirationMinutes)
        };
        services.AddSingleton(cacheConfiguration);
        
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
        });

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        #endregion

        #region MassTransit Configuration

        services.AddMassTransit(x =>
        {
            x.UsingRabbitMq((context, config) =>
            {
                var uri = new Uri(rabbitMqConnectionString);

                config.Host(uri.Host, h =>
                {
                    if (string.IsNullOrEmpty(uri.UserInfo)) return;

                    var userInfo = uri.UserInfo.Split(':');
                    h.Username(userInfo[0]);

                    if (userInfo.Length > 1)
                    {
                        h.Password(userInfo[1]);
                    }
                });
                config.ConfigureEndpoints(context);
            });
        });

        #endregion

        services.AddDbContext<ReadOnlyDbContext>(options => options.UseNpgsql(readonlyConnectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IReadOnlyRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ICachingService, RedisCachingService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IOtpService, OtpService>();

        services.AddHttpContextAccessor();
    }
}