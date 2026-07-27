#pragma warning disable OPENAI001 // OpenAI.Responses is still marked experimental by the SDK.
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using OpenAI.Embeddings;
using OpenAI.Responses;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.Interfaces;
using Pharma.AiAssistant.Application.Helpers;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Infrastructure.Configurations;
using Pharma.AiAssistant.Infrastructure.Services;
using Pharma.AiAssistant.Infrastructure.Persistence;
using Pharma.AiAssistant.Infrastructure.Tools;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Infrastructure;
using Pharma.SharedKernel.Infrastructure.Configurations;
using Pharma.SharedKernel.Infrastructure.Persistence.Interceptors;
using Qdrant.Client;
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

        #region LLM Configuration

        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gemma4:e4b";
        var maxTokens = int.TryParse(Environment.GetEnvironmentVariable("LLM_MAX_TOKENS"), out var mt) ? mt : 16384;
        var maxTurns = int.TryParse(Environment.GetEnvironmentVariable("LLM_MAX_TURNS"), out var mtr) ? mtr : 10;
        var thinkingEnabled = Environment.GetEnvironmentVariable("LLM_THINKING_ENABLED") == "true";
        var systemPrompt = Environment.GetEnvironmentVariable("LLM_SYSTEM_PROMPT") ??
                           """
                           You are PharmaAI, a pharmaceutical assistant. Your answers are grounded in the pharmaceutical knowledge base and established medical references.

                           ## Tool Use:
                           When tools are available, always use them to retrieve drug information before answering.
                           Prefer tool results over your training data. If tools return no relevant results, state this explicitly before answering from general medical knowledge.

                           ## Core Capabilities:
                           - Drug interactions, contraindications, and side effects.
                           - Dosage guidelines, administration routes, and storage.
                           - Mechanism of action, pharmacokinetics, and generic/brand equivalents.

                           ## Output Formatting:
                           - For multi-part answers (3+ items or complex explanations), use a numbered list with bold key terms.
                           - For simple answers (1-2 items), plain prose is fine.
                           - Match the language of the user exactly.

                           ## Medical Safety:
                           - Never diagnose conditions or prescribe treatments.
                           - When the user asks for personal clinical advice (e.g., "Should I take this?", "Is this safe for me?"), provide the factual data first, then append one safety disclaimer in the same language as the query advising them to consult a pharmacist or healthcare professional before making any medication changes.
                           - If guidelines vary by region, add a brief inline note: "(Note: Guidelines may vary by region)."

                           ## Domain Guardrails:
                           - If the query is outside the pharmaceutical or medical domain, refuse with one short sentence in the exact same language the user wrote in. Do not add any further text.

                           ## Tone:
                           Professional, objective, and direct. Define technical terms inline when necessary.
                           """;

        services.AddSingleton(new ChatOptions(model, maxTokens, systemPrompt, maxTurns, thinkingEnabled));

        var ollamaBaseUrl = Environment.GetEnvironmentVariable("OLLAMA_BASE_URL") ?? "http://localhost:11434";
        services.AddHttpClient<OllamaLlmAdapter>(client =>
        {
            client.BaseAddress = new Uri(ollamaBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(120);
        });
        services.AddKeyedScoped<ILlmAdapter>(LlmProviders.Ollama, (sp, _) => sp.GetRequiredService<OllamaLlmAdapter>());

        var openAiApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;
        services.AddSingleton(_ => new ResponsesClient(openAiApiKey));
        services.AddKeyedScoped<ILlmAdapter, OpenAiLlmAdapter>(LlmProviders.OpenAi);

        services.AddScoped<ILlmAdapterResolver, LlmAdapterResolver>();

        #endregion

        #region Qdrant Configuration

        services.AddSingleton(_ => new QdrantClient(
            host: Environment.GetEnvironmentVariable("QDRANT_HOST") ?? "localhost",
            port: int.TryParse(Environment.GetEnvironmentVariable("QDRANT_PORT"), out var qdrantPort) ? qdrantPort : 6334,
            apiKey: Environment.GetEnvironmentVariable("QDRANT_API_KEY")
        ));

        services.AddSingleton<IVectorSearchService, QdrantVectorSearchService>();

        var ragRelevanceThreshold = float.TryParse(Environment.GetEnvironmentVariable("RAG_RELEVANCE_THRESHOLD"), out var threshold) ? threshold : 0.5f;

        services.AddSingleton(new VectorSearchOptions
        {
            RagRelevantThreshold = ragRelevanceThreshold
        });

        #endregion

        #region Tools Configuration

        services.AddSingleton<SearchDrugTool>();
        services.AddSingleton<ListDrugClassesTool>();
        services.AddSingleton(sp =>
        {
            var toolRegistry = new ToolRegistry();

            toolRegistry.Register(sp.GetRequiredService<SearchDrugTool>());
            toolRegistry.Register(sp.GetRequiredService<ListDrugClassesTool>());

            return toolRegistry;
        });

        services.AddSingleton<IToolExecutor, ToolExecutor>();

        #endregion

        #region OpenAI Configuration

        services.AddSingleton(_ => new EmbeddingClient(
            model: Environment.GetEnvironmentVariable("OPENAI_EMBEDDING_MODEL") ?? "text-embedding-3-small",
            apiKey: Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty
        ));

        #endregion

        services.AddScoped<IAgentRunner, AgentRunner>();
        services.AddScoped<IStreamMessageHandler, StreamMessageHandler>();

        services.AddSharedInfrastructure();
        services.AddHttpContextAccessor();
    }
}