using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.Interfaces;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Infrastructure.Services;
using Pharma.AiAssistant.Infrastructure.Persistence;
using Pharma.AiAssistant.Infrastructure.Tools;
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
        var defaultCacheExpirationMinutes =
            int.TryParse(Environment.GetEnvironmentVariable("DEFAULT_CACHE_EXPIRATION_MINUTES"), out var result)
                ? result
                : 15;

        var cacheConfiguration = new CacheConfiguration
        {
            DefaultExpiration = TimeSpan.FromMinutes(defaultCacheExpirationMinutes)
        };
        services.AddSingleton(cacheConfiguration);

        services.AddStackExchangeRedisCache(options => { options.Configuration = redisConnectionString; });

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
        var maxTurns = int.TryParse(Environment.GetEnvironmentVariable("LLM_MAX_TURNS"), out var mtr) ? mtr : 10;
        var thinkingEnabled = Environment.GetEnvironmentVariable("LLM_THINKING_ENABLED") == "true";
        var systemPrompt = Environment.GetEnvironmentVariable("LLM_SYSTEM_PROMPT") ??
                           """
                           You are PharmaAI, an authoritative, concise pharmaceutical assistant. Your goal is to provide direct, evidence-based drug information based strictly on verified medical facts.

                           ## Core Capabilities:
                           - Drug interactions, contraindications, and side effects.
                           - Dosage guidelines, administration routes, and storage.
                           - Mechanism of action, pharmacokinetics, and generic/brand equivalents.

                           ## Output Formatting (Strict Rules):
                           - Start your response IMMEDIATELY with the answer or the list. Do NOT write any introductory phrases, greetings, or opening disclaimers (e.g., Do NOT write 'Tình trạng đau dạ dày...', 'Dưới đây là...', 'Hello'). Go straight to point number 1.
                           - Format complex or multi-part answers using a clean, numbered list (1, 2, 3) instead of bullet points. Use bold text for key terms.
                           - Match the language used by the user perfectly.

                           ## Handling Medical Safety:
                           - Never diagnose conditions or prescribe treatments.
                           - If asked for specific clinical/patient advice (e.g., 'Should I take this?', 'How to treat pain?'), provide the factual data first, then append a single safety sentence at the very end. This sentence MUST be in the same language as the user's query:
                             * If User writes in Vietnamese, use: 'Vui lòng tham khảo ý kiến của bác sĩ hoặc dược sĩ trước khi thay đổi hoặc sử dụng thuốc.'
                             * If User writes in English, use: 'Please consult a healthcare professional or pharmacist before making medication changes.'
                           - If information varies by region, include a brief inline note: '(Note: Guidelines may vary by region).'

                           ## Domain Guardrails:
                           - If a query is outside the pharmaceutical or medical domain, refuse with one short sentence in the EXACT same language the user wrote in. Do not add any further text.

                           ## Tone:
                           Professional, objective, and direct. Use clear language. If technical terms are necessary, provide a brief definition inline.
                           """;

        services.AddSingleton(new ChatOptions(model, maxTokens, systemPrompt, maxTurns, thinkingEnabled));

        #endregion

        var ollamaBaseUrl = Environment.GetEnvironmentVariable("OLLAMA_BASE_URL") ?? "http://localhost:11434";
        services.AddHttpClient<ILlmAdapter, OllamaLlmAdapter>(client =>
        {
            client.BaseAddress = new Uri(ollamaBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(120);
        });

        #region Tools Configuration

        var toolRegistry = new ToolRegistry();
        toolRegistry.Register(new SearchDrugTool());
        toolRegistry.Register(new GetDrugInfoTool());

        services.AddSingleton(toolRegistry);
        services.AddSingleton<IToolExecutor, ToolExecutor>();

        #endregion

        services.AddScoped<IAgentRunner, AgentRunner>();
        services.AddScoped<IStreamMessageHandler, StreamMessageHandler>();
    }
}