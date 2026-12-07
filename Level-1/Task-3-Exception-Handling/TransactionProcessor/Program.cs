using TransactionProcessor.Presentation;

using Serilog;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Logging;
using TransactionProcessor.Models;
using TransactionProcessor.Verification;

// Use deterministic UTF-8 decoding for redirected console input.
if (Console.IsInputRedirected)
{
    Console.InputEncoding = new System.Text.UTF8Encoding(false);
}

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
    // ALL VERIFICATION SUITES
    // ==========================================

    if (HasArgument("--verify-all"))
    {
        int domainResult = DomainVerification.Run();

        int infrastructureResult =
            InfrastructureVerification.Run();

        int transactionResult =
            TransactionVerification.Run();

        Environment.ExitCode =
            domainResult == 0 &&
            infrastructureResult == 0 &&
            transactionResult == 0
                ? 0
                : 1;

        Log.Information(
            "Combined verification finished. " +
            "DomainResult: {DomainResult}, " +
            "InfrastructureResult: {InfrastructureResult}, " +
            "TransactionResult: {TransactionResult}, " +
            "ExitCode: {ExitCode}",
            domainResult,
            infrastructureResult,
            transactionResult,
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // TRANSACTION ENGINE VERIFICATION
    // ==========================================

    if (HasArgument("--verify-transactions"))
    {
        Environment.ExitCode =
            TransactionVerification.Run();

        Log.Information(
            "Transaction verification finished. " +
            "ExitCode: {ExitCode}",
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // INFRASTRUCTURE VERIFICATION
    // ==========================================

    if (HasArgument("--verify-infrastructure"))
    {
        Environment.ExitCode =
            InfrastructureVerification.Run();

        Log.Information(
            "Infrastructure verification finished. " +
            "ExitCode: {ExitCode}",
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // DOMAIN VERIFICATION
    // ==========================================

    if (HasArgument("--verify"))
    {
        Environment.ExitCode =
            DomainVerification.Run();

        Log.Information(
            "Domain verification finished. " +
            "ExitCode: {ExitCode}",
            Environment.ExitCode);

        return;
    }

    // ==========================================
    // INTEGRATED TRANSACTION DEMONSTRATION
    // ==========================================

    // ==========================================
    // INTERACTIVE CONSOLE APPLICATION
    // ==========================================

    if (HasArgument("--interactive") ||
        HasArgument("--empty"))
    {
        TransactionApplication.Run(
            Log.Logger,
            seedAccounts: !HasArgument("--empty"));

        return;
    }

    if (HasArgument("--demo-transactions"))
    {
        TransactionDemonstration.Run(Log.Logger);

        return;
    }

    // ==========================================
    // ORIGINAL ACCOUNT DEMONSTRATION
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
    Log.Information(
        "Transaction Processor shutting down.");

    Log.CloseAndFlush();
}

bool HasArgument(string argument)
{
    return args.Contains(
        argument,
        StringComparer.OrdinalIgnoreCase);
}
