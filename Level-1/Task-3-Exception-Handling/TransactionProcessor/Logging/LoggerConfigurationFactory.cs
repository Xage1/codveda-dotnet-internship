using Serilog;
using Serilog.Core;
using Serilog.Formatting.Json;

namespace TransactionProcessor.Logging;

internal static class LoggerConfigurationFactory
{
    public static Logger CreateLogger(
        bool enableDebugLogging = false)
    {
        string logDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "logs");

        Directory.CreateDirectory(logDirectory);

        var configuration = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .Enrich.WithProperty(
                "Application",
                "TransactionProcessor")
            .Enrich.WithProperty(
                "Internship",
                "Codveda Technologies")
            .WriteTo.Console(
                outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] " +
                    "{Message:lj}{NewLine}{Exception}")
            .WriteTo.File(
                new JsonFormatter(renderMessage: true),
                Path.Combine(
                    logDirectory,
                    "transactions-.json"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true);

        if (enableDebugLogging)
        {
            configuration.MinimumLevel.Debug();
        }
        else
        {
            configuration.MinimumLevel.Information();
        }

        return configuration.CreateLogger();
    }
}