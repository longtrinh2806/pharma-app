using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pharma.Identity.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by `dotnet ef` (migrations add / script / etc.).
/// Bypasses the application host so EF tooling doesn't need JWT / Redis / RabbitMQ env vars.
/// Only the DB connection string is required — falls back to the local dev value.
/// </summary>
public class WriteDbContextFactory : IDesignTimeDbContextFactory<WriteDbContext>
{
    private const string LocalDevConnectionString =
        "Host=localhost;Port=5432;Database=pharma-db;Username=longtk5;Password=12345;SSL Mode=Disable;Include Error Detail=true";

    public WriteDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? LocalDevConnectionString;

        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new WriteDbContext(options);
    }
}
