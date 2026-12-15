using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Pharma.Identity.Infrastructure.Persistence;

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
                logger.LogInformation("Applying migrations for Identity database (Attempt {Attempt}/{MaxRetries})...", i, maxRetries);
                context.Database.Migrate();
                logger.LogInformation("Identity database migrations applied successfully.");
                return; // Success!
            }
            catch (Exception ex) when (i < maxRetries)
            {
                logger.LogWarning("Database is not ready yet. Retrying in {Delay}ms... (Error: {Message})", delayMilliseconds, ex.Message);
                Thread.Sleep(delayMilliseconds);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred after {MaxRetries} attempts while applying Identity database migrations.", maxRetries);
                throw;
            }
        }
    }
}
