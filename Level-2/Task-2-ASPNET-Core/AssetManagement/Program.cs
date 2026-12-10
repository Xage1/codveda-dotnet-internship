using AssetManagement.Middleware;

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
var testApiRequested = args.Any(arg =>
    string.Equals(
        arg,
        "--test-api",
        StringComparison.OrdinalIgnoreCase));

if (testApiRequested)
{
    if (args.Length != 1)
    {
        Console.Error.WriteLine(
            "--test-api must be used without additional arguments.");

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
if (testApiRequested)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Test API requires the Development environment.");
    }

    var testConnection =
        new Npgsql.NpgsqlConnectionStringBuilder(connectionString);

    if (testConnection.Database != "asset_management")
    {
        throw new InvalidOperationException(
            "Unexpected source database for test API.");
    }

    testConnection.Database = "asset_management_test";

    connectionString = testConnection.ConnectionString;

    builder.WebHost.UseUrls("http://127.0.0.1:5081");

    Console.WriteLine(
        "[TEST API] Database: asset_management_test");

    Console.WriteLine(
        "[TEST API] Address: http://127.0.0.1:5081");
}

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseNpgsql(connectionString));

builder.Services.AddRepositories();
builder.Services.AddBusinessServices();
builder.Services.AddScoped<AssetManagement.Services.AllocationDirectoryService>();
builder.Services.AddScoped<AssetManagement.Services.MaintenanceDirectoryService>();

builder.Services.AddControllersWithViews();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "EAMS Enterprise API",
        Version = "v1",
        Description =
            "Enterprise Asset Management System. " +
            "Asset inventory, organizational management, " +
            "allocation, maintenance and financial analytics."
    });

    options.CustomSchemaIds(type =>
        type.FullName?.Replace("+", ".") ?? type.Name);
});

builder.Services.AddHealthChecks();

builder.Services.AddEnterpriseSeeding();

var app = builder.Build();

if (testApiRequested)
{
    using var scope = app.Services.CreateScope();

    var database = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    if (database.Database.GetDbConnection().Database
        != "asset_management_test")
    {
        throw new InvalidOperationException(
            "Test API database isolation check failed.");
    }

    if (!await database.Database.CanConnectAsync())
    {
        throw new InvalidOperationException(
            "Cannot connect to the isolated test database.");
    }

    app.MapGet("/verification/environment", () =>
        Results.Ok(new
        {
            mode = "http-verification",
            database = "asset_management_test"
        }));

    Console.WriteLine(
        "[PASS] Test database isolation verified.");
}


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
app.UseMiddleware<ApiExceptionMiddleware>();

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
