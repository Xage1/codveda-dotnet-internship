using AssetManagement.Data;
using AssetManagement.Data.Seeders;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Extensions;

public static class DatabaseSeedingExtensions
{
    public static IServiceCollection AddEnterpriseSeeding(
        this IServiceCollection services)
    {
        services.AddScoped<EnterpriseDataSeeder>();

        return services;
    }

    public static async Task<bool> HandleSeedingCommandAsync(
        this WebApplication app,
        string[] args,
        CancellationToken cancellationToken = default)
    {
        if (!args.Contains(
                "--seed",
                StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!app.Environment.IsDevelopment() &&
            !app.Environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException(
                "Demonstration seeding is permitted only " +
                "in Development or Testing environments.");
        }

        await using var scope =
            app.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var pendingMigrations = await context.Database
            .GetPendingMigrationsAsync(cancellationToken);

        if (pendingMigrations.Any())
        {
            throw new InvalidOperationException(
                "Apply pending migrations before seeding.");
        }

        var seeder = scope.ServiceProvider
            .GetRequiredService<EnterpriseDataSeeder>();

        await seeder.SeedAsync(cancellationToken);

        return true;
    }
}
