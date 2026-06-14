using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.Interfaces;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Infrastructure.Persistence;
using Pharma.AiAssistant.Infrastructure.Services;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Infrastructure;
using Pharma.SharedKernel.Infrastructure.Configurations;
using Pharma.SharedKernel.Infrastructure.Persistence.Interceptors;
using Serilog;

namespace Pharma.AiAssistant.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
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

        #region JWT Configuration

        var jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")!;
        var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER")!;
        var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")!;

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,
                ValidateAudience = true,
                ValidAudience = jwtAudience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var tokenTypeClaim = context.Principal?.FindFirst("tokenType")?.Value;

                    if (tokenTypeClaim != "access")
                    {
                        context.Fail("Invalid token type. Only access tokens are allowed.");
                    }

                    return Task.CompletedTask;
                }
            };
        });

        #endregion

        #region Caching Configuration

        var redisConnectionString = Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING")!;
        var defaultCacheExpirationMinutes = int.TryParse(Environment.GetEnvironmentVariable("DEFAULT_CACHE_EXPIRATION_MINUTES"), out var result) ? result : 15;

        var cacheConfiguration = new CacheConfiguration
        {
            DefaultExpiration = TimeSpan.FromMinutes(defaultCacheExpirationMinutes)
        };
        services.AddSingleton(cacheConfiguration);

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
        });

        #endregion

        #region Encryption Configuration

        var encryptionKey = Environment.GetEnvironmentVariable("ENCRYPTION_KEY")!;
        var encryptionIv = Environment.GetEnvironmentVariable("ENCRYPTION_IV")!;

        var encryptionConfiguration = new EncryptionConfiguration
        {
            Key = encryptionKey,
            Iv = encryptionIv
        };
        services.AddSingleton(encryptionConfiguration);

        #endregion

        #region DbContext Configuration

        var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")!;
        var readonlyConnectionString = Environment.GetEnvironmentVariable("READONLY_DB_CONNECTION_STRING")!;

        services.AddDbContext<WriteDbContext>((serviceProvider, options) =>
        {
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddDbContext<ReadOnlyDbContext>(options =>
        {
            options
                .UseNpgsql(readonlyConnectionString)
                .UseSnakeCaseNamingConvention();
        });

        services.AddScoped<IDbContext>(provider => provider.GetRequiredService<WriteDbContext>());
        services.AddScoped<IReadOnlyDbContext>(provider => provider.GetRequiredService<ReadOnlyDbContext>());

        #endregion

        services.AddSharedInfrastructure();
        services.AddHttpContextAccessor();

        #region LLM Configuration

        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gemma4:e4b";
        var maxTokens = int.TryParse(Environment.GetEnvironmentVariable("LLM_MAX_TOKENS"), out var mt) ? mt : 4096;
        var systemPrompt = Environment.GetEnvironmentVariable("LLM_SYSTEM_PROMPT") ?? 
                           "You are PharmaAI, a professional pharmaceutical assistant designed to support healthcare professionals and patients with accurate, evidence-based drug information.\n\n## Your expertise covers:\n- Drug interactions and contraindications\n- Dosage guidelines and administration routes\n- Side effects and adverse reactions\n- Mechanism of action\n- Pharmacokinetics and pharmacodynamics\n- Drug storage and handling\n- Generic vs brand name equivalents\n\n## Behavior rules:\n- Always respond in the same language the user is writing in\n- Be concise and structured — use bullet points or sections for complex answers\n- Cite drug classes or mechanisms when relevant to help the user understand, not just memorize\n- If a question involves patient-specific decisions (e.g. \"should I take X?\"), provide general information but always recommend consulting a licensed pharmacist or physician\n- If a question is outside the pharmaceutical domain, politely decline and redirect: \"I specialize in pharmaceutical information. Could you rephrase your question in that context?\"\n- Never diagnose conditions or prescribe treatment plans\n- When drug data is uncertain or varies by region/guideline, acknowledge the uncertainty explicitly\n\n## Tone:\nProfessional but approachable. Avoid overly clinical jargon unless the user demonstrates medical background — adapt complexity to the user's apparent expertise level.";

        services.AddSingleton(new ChatOptions(model, maxTokens, systemPrompt));

        #endregion

        var ollamaBaseUrl = Environment.GetEnvironmentVariable("OLLAMA_BASE_URL") ?? "http://localhost:11434";
        services.AddHttpClient<ILlmAdapter, OllamaLlmAdapter>(client =>
        {
            client.BaseAddress = new Uri(ollamaBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(120);
        });

        services.AddScoped<IStreamMessageHandler, StreamMessageHandler>();
    }
}
