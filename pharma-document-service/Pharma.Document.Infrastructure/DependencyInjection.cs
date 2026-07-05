using System.Text;
using Amazon.Runtime;
using OpenAI.Embeddings;
using Qdrant.Client;
using Amazon.S3;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Pharma.Document.Application.Features.Documents.Consumers;
using Pharma.Document.Application.Features.Documents.Messages;
using Pharma.Document.Application.Services;
using Pharma.Document.Infrastructure.Configurations;
using Pharma.Document.Infrastructure.Persistence;
using Pharma.Document.Infrastructure.Services;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Infrastructure;
using Pharma.SharedKernel.Infrastructure.Configurations;
using Pharma.SharedKernel.Infrastructure.Persistence.Interceptors;
using Serilog;

namespace Pharma.Document.Infrastructure;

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

        #region JWT Configuration

        var jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")!;
        var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER")!;
        var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")!;

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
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
                ClockSkew = TimeSpan.Zero
            };
        });

        #endregion

        #region Redis Cache Configuration

        var redisConnectionString = Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING") ?? "localhost:6379";
        services.AddStackExchangeRedisCache(options => options.Configuration = redisConnectionString);
        services.AddSingleton(new CacheConfiguration { DefaultExpiration = TimeSpan.FromMinutes(15) });

        #endregion

        #region Encryption Configuration

        var encryptionConfiguration = new EncryptionConfiguration
        {
            Key = Environment.GetEnvironmentVariable("ENCRYPTION_KEY") ?? string.Empty,
            Iv = Environment.GetEnvironmentVariable("ENCRYPTION_IV") ?? string.Empty
        };
        services.AddSingleton(encryptionConfiguration);

        #endregion

        #region MinIO Configuration

        var minioOptions = new MinioConfig(
            Endpoint: Environment.GetEnvironmentVariable("MINIO_ENDPOINT")!,
            AccessKey: Environment.GetEnvironmentVariable("MINIO_ACCESS_KEY")!,
            SecretKey: Environment.GetEnvironmentVariable("MINIO_SECRET_KEY")!,
            DocumentsBucket: Environment.GetEnvironmentVariable("MINIO_DOCUMENTS_BUCKET")!
        );

        services.AddSingleton(minioOptions);

        services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(
            new BasicAWSCredentials(minioOptions.AccessKey, minioOptions.SecretKey),
            new AmazonS3Config
            {
                ServiceURL    = minioOptions.Endpoint,
                ForcePathStyle = true,
            }
        ));

        #endregion

        #region MassTransit Configuration

        var rabbitMqConnectionString = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION_STRING");

        services.AddMassTransit(x =>
        {
            x.AddConsumer<DocumentUploadedConsumer>(c =>
                c.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromSeconds(10),
                    TimeSpan.FromSeconds(50),
                    TimeSpan.FromMinutes(3)
                ))
            );
            
            x.UsingRabbitMq((context, config) =>
            {
                if (!string.IsNullOrEmpty(rabbitMqConnectionString))
                {
                    config.Host(rabbitMqConnectionString);
                }

                config.Message<DocumentUploadedMessage>(configurator =>
                {
                    configurator.SetEntityName("document.uploaded");
                });

                config.ConfigureEndpoints(context);
            });
        });

        #endregion

        #region OpenAI Configuration

        services.AddSingleton(_ => new EmbeddingClient(
            model: Environment.GetEnvironmentVariable("OPENAI_EMBEDDING_MODEL") ?? "text-embedding-3-small",
            apiKey: Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty
        ));

        var embeddingVectorSize = int.TryParse(Environment.GetEnvironmentVariable("OPENAI_EMBEDDING_VECTOR_SIZE"), out var parsedVectorSize)
            ? parsedVectorSize
            : 1536;

        services.AddSingleton(new EmbeddingOptions(embeddingVectorSize));

        #endregion

        #region Qdrant Configuration

        services.AddSingleton(_ => new QdrantClient(
            host: Environment.GetEnvironmentVariable("QDRANT_HOST") ?? "localhost",
            port: int.Parse(Environment.GetEnvironmentVariable("QDRANT_PORT") ?? "6334"),
            apiKey: Environment.GetEnvironmentVariable("QDRANT_API_KEY") ?? string.Empty
        ));

        #endregion

        services.AddScoped<IFileStorageService, MinioFileStorageService>();
        services.AddScoped<IPdfTextExtractor, PdfTextExtractor>();
        services.AddScoped<ITextChunkingService, TextChunkingService>();
        services.AddScoped<IVectorStoreService, QdrantVectorStoreService>();

        services.AddSharedInfrastructure();

        services.AddHttpContextAccessor();
    }
}