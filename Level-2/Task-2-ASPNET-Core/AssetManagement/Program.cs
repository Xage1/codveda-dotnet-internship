
using AssetManagement.Data;
using AssetManagement.Extensions;
using AssetManagement.Verification;
using Microsoft.EntityFrameworkCore;
using Serilog;

var seedRequested = args.Any(x =>
    string.Equals(
        x,
        "--seed",
        StringComparison.OrdinalIgnoreCase));

var verifyRepositoriesRequested = args.Any(x =>
    string.Equals(
        x,
        "--verify-repositories",
        StringComparison.OrdinalIgnoreCase));

if (seedRequested && verifyRepositoriesRequested)
{
    Console.Error.WriteLine(
        "Run seeding and repository verification separately.");

    Environment.ExitCode = 1;

    return;
}

var applicationArgs = args.Where(x =>
    !string.Equals(
        x,
        "--seed",
        StringComparison.OrdinalIgnoreCase)
    &&
    !string.Equals(
        x,
        "--verify-repositories",
        StringComparison.OrdinalIgnoreCase))
    .ToArray();

var verifyBusinessRequested = args.Any(
    arg => string.Equals(
        arg, "--verify-business",
        StringComparison.OrdinalIgnoreCase));

if (verifyBusinessRequested)
{
    if (args.Length != 1)
    {
        Console.Error.WriteLine(
            "--verify-business must be used independently.");

        Environment.ExitCode = 1;
        return;
    }

    args = Array.Empty<string>();
}
var builder = WebApplication.CreateBuilder(applicationArgs);

builder.Host.UseSerilog(
    (context, services, configuration) =>
    {
        configuration
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .Enrich.WithProperty(
                "Application",
                "AssetManagement")
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(
                    builder.Environment.ContentRootPath,
                    "logs",
                    "asset-management-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true);
    });

var connectionString =
    builder.Configuration.GetConnectionString(
        "DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection has not been configured.");

if (verifyBusinessRequested)
{
    var testConnection =
        new Npgsql.NpgsqlConnectionStringBuilder(connectionString);

    if (testConnection.Database != "asset_management")
    {
        throw new InvalidOperationException(
            "Unexpected source database for business verification.");
    }

    testConnection.Database = "asset_management_test";

    connectionString = testConnection.ConnectionString;
}
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseNpgsql(connectionString));

builder.Services.AddRepositories();
builder.Services.AddBusinessServices();

builder.Services.AddControllersWithViews();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

builder.Services.AddHealthChecks();

builder.Services.AddEnterpriseSeeding();

var app = builder.Build();

if (verifyBusinessRequested)
{
    try
    {
        Environment.ExitCode =
            await BusinessVerification.RunAsync(app.Services);
    }
    finally
    {
        await app.DisposeAsync();
    }

    return;
}


if (verifyRepositoriesRequested)
{
    try
    {
        Environment.ExitCode =
            await RepositoryVerification.RunAsync(
                app.Services);
    }
    finally
    {
        await app.DisposeAsync();
    }

    return;
}

if (await app.HandleSeedingCommandAsync(args))
{
    await app.DisposeAsync();

    return;
}

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllers();

app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();