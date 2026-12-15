using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Pharma.Document.Infrastructure.Persistence;

public static class MigrationExtensions
{
    public static void ApplyMigrations(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        using var context = scope.ServiceProvider.GetRequiredService<WriteDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<WriteDbContext>>();

        const int maxRetries = 5;
        const int delayMilliseconds = 3000;

        for (var i = 1; i <= maxRetries; i++)
        {
            try
            {
                logger.LogInformation("Applying migrations for Document database (Attempt {Attempt}/{MaxRetries})...", i, maxRetries);
                context.Database.Migrate();
                logger.LogInformation("Document database migrations applied successfully.");

                RunSeedScripts(context, logger);
                return;
            }
            catch (Exception ex) when (i < maxRetries)
            {
                logger.LogWarning("Database is not ready yet. Retrying in {Delay}ms... (Error: {Message})", delayMilliseconds, ex.Message);
                Thread.Sleep(delayMilliseconds);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred after {MaxRetries} attempts while applying Document database migrations.", maxRetries);
                throw;
            }
        }
    }

    private static void RunSeedScripts(WriteDbContext context, ILogger logger)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var seedResources = assembly.GetManifestResourceNames()
            .Where(name => name.Contains(".Seeds.") && name.EndsWith(".sql"))
            .OrderBy(name => name);

        foreach (var resource in seedResources)
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            var sql = reader.ReadToEnd();

            logger.LogInformation("Running seed script: {Resource}", resource);
            context.Database.ExecuteSqlRaw(sql);
        }
    }
}
