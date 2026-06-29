using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Data;

public sealed class DatabaseInitializerHostedService(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    ILogger<DatabaseInitializerHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Database:InitializeOnStartup", true))
        {
            return;
        }

        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HomeSpaceDbContext>();

        logger.LogInformation("Initializing HomeSpace database.");
        await db.Database.MigrateAsync(cancellationToken);
        await DataSeeder.SeedAsync(db, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
