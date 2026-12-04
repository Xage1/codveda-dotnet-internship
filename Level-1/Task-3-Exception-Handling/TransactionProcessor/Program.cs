
using Serilog;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Logging;
using TransactionProcessor.Models;
using TransactionProcessor.Verification;

bool debugMode = args.Contains(
    "--debug",
    StringComparer.OrdinalIgnoreCase);

try
{
    Log.Logger = LoggerConfigurationFactory
        .CreateLogger(debugMode);

    Log.Information(
        "Transaction Processor starting. DebugMode: {DebugMode}",
        debugMode);

    // ==========================================
    // INFRASTRUCTURE VERIFICATION
    // ==========================================

    if (args.Contains(
        "--verify-infrastructure",
        StringComparer.OrdinalIgnoreCase))
    {
        Environment.ExitCode =
            InfrastructureVerification.Run();

        Log.Information(
            "Infrastructure verification finished with exit code {ExitCode}",
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // COMBINED VERIFICATION
    // ==========================================

    if (args.Contains(
        "--verify-all",
        StringComparer.OrdinalIgnoreCase))
    {
        int domainResult = DomainVerification.Run();

        int infrastructureResult =
            InfrastructureVerification.Run();

        Environment.ExitCode =
            domainResult == 0 &&
            infrastructureResult == 0
                ? 0
                : 1;

        Log.Information(
            "Combined verification finished. " +
            "DomainResult: {DomainResult}, " +
            "InfrastructureResult: {InfrastructureResult}, " +
            "ExitCode: {ExitCode}",
            domainResult,
            infrastructureResult,
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // DOMAIN VERIFICATION
    // ==========================================

    if (args.Contains(
        "--verify",
        StringComparer.OrdinalIgnoreCase))
    {
        Environment.ExitCode = DomainVerification.Run();

        Log.Information(
            "Domain verification finished with exit code {ExitCode}",
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // ACCOUNT DEMONSTRATION
    // ==========================================

    Console.WriteLine();
    Console.WriteLine("========================================");
    Console.WriteLine(" RESILIENT TRANSACTION PROCESSOR");
    Console.WriteLine(" Codveda .NET Internship");
    Console.WriteLine("========================================");
    Console.WriteLine();

    var account = new Account(
        "ACC001",
        "Demonstration Account",
        50000m);

    Log.Information(
        "Account created: {AccountNumber}, Balance: {Balance}",
        account.AccountNumber,
        account.Balance);

    account.Credit(10000m);

    Log.Information(
        "Deposit completed. Amount: {Amount}, Balance: {Balance}",
        10000m,
        account.Balance);

    account.Debit(15000m);

    Log.Information(
        "Withdrawal completed. Amount: {Amount}, Balance: {Balance}",
        15000m,
        account.Balance);

    try
    {
        Log.Information(
            "Attempting withdrawal of {Amount}",
            100000m);

        account.Debit(100000m);
    }
    catch (InsufficientFundsException exception)
    {
        Log.Warning(
            exception,
            "Withdrawal rejected. ErrorCode: {ErrorCode}, " +
            "AvailableBalance: {AvailableBalance}, " +
            "RequestedAmount: {RequestedAmount}",
            exception.ErrorCode,
            exception.AvailableBalance,
            exception.RequestedAmount);
    }
    finally
    {
        Log.Information(
            "Withdrawal demonstration finished.");
    }

    Console.WriteLine();
    Console.WriteLine("========== FINAL ACCOUNT ==========");
    Console.WriteLine(account);
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception);

    Log.Fatal(
        exception,
        "Application terminated unexpectedly.");

    Environment.ExitCode = 1;
}
finally
{
    Log.Information("Transaction Processor shutting down.");

    Log.CloseAndFlush();
}
