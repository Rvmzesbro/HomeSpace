using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HomeSpaceApi.Data;

public sealed class HomeSpaceDbContextFactory : IDesignTimeDbContextFactory<HomeSpaceDbContext>
{
    public HomeSpaceDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? "Production";

        var basePath = Directory.GetCurrentDirectory();
        var projectPath = File.Exists(Path.Combine(basePath, "appsettings.json"))
            ? basePath
            : Path.Combine(basePath, "HomeSpaceApi");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(projectPath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

        var options = new DbContextOptionsBuilder<HomeSpaceDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new HomeSpaceDbContext(options);
    }
}
