using Serilog;
using TransactionProcessor.Repositories;
using TransactionProcessor.Services;

namespace TransactionProcessor.Presentation;

internal static class TransactionApplication
{
    public static void Run(
        ILogger logger, bool seedAccounts = true)
    {
        var accounts = new InMemoryAccountRepository();
        var transactions = new InMemoryTransactionRepository();
        var simulator = new FailureSimulator();

        var retry = new RetryService(
            logger,
            maxAttempts: 3,
            initialDelay: TimeSpan.FromMilliseconds(200));

        var accountService = new AccountService(
            accounts, logger);

        var transactionService = new TransactionService(
            accounts,
            transactions,
            retry,
            simulator,
            logger);

        if (seedAccounts)
        {
            accountService.CreateAccount(
                "ACC001",
                "Demonstration Source Account",
                50000m);

            accountService.CreateAccount(
                "ACC002",
                "Demonstration Destination Account",
                20000m);

            accountService.CreateAccount(
                "ACC003",
                "Demonstration Savings Account",
                10000m);

            logger.Information(
                "Three demonstration accounts initialized.");
        }

        var console = new TransactionConsole(
            accountService,
            transactionService,
            transactions,
            simulator,
            logger);

        console.Run();
    }
}
