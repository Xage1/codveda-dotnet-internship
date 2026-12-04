
using Serilog;
using TransactionProcessor.Enums;
using TransactionProcessor.Models;
using TransactionProcessor.Repositories;
using TransactionProcessor.Services;

namespace TransactionProcessor.Verification;

internal static class TransactionDemonstration
{
    public static void Run(ILogger logger)
    {
        var accounts = new InMemoryAccountRepository();

        var transactions =
            new InMemoryTransactionRepository();

        var simulator = new FailureSimulator();

        var retry = new RetryService(logger);

        var accountService = new AccountService(
            accounts,
            logger);

        var service = new TransactionService(
            accounts,
            transactions,
            retry,
            simulator,
            logger);

        var source = accountService.CreateAccount(
            "ACC001",
            "Source Account",
            50000m);

        var destination = accountService.CreateAccount(
            "ACC002",
            "Destination Account",
            20000m);

        Console.WriteLine();
        Console.WriteLine(
            "========== TRANSACTION ENGINE DEMONSTRATION ==========");

        DisplayBalances();

        // Scenario 1: Successful deposit.

        Execute(
            "SUCCESSFUL DEPOSIT",
            new Transaction(
                "DEMO-001",
                TransactionType.Deposit,
                10000m,
                destinationAccountId: source.Id));

        // Scenario 2: Successful withdrawal.

        Execute(
            "SUCCESSFUL WITHDRAWAL",
            new Transaction(
                "DEMO-002",
                TransactionType.Withdrawal,
                5000m,
                sourceAccountId: source.Id));

        // Scenario 3: Successful transfer.

        Execute(
            "SUCCESSFUL TRANSFER",
            CreateTransfer("DEMO-003", 15000m));

        // Scenario 4: Insufficient funds.

        Execute(
            "INSUFFICIENT FUNDS",
            CreateTransfer("DEMO-004", 100000m));

        // Scenario 5: Transient failure recovery.

        simulator.ConfigureTransientFailures(2);

        Execute(
            "TRANSIENT FAILURE RECOVERY",
            CreateTransfer("DEMO-005", 5000m));

        // Scenario 6: Retry exhaustion.

        simulator.ConfigureTransientFailures(5);

        Execute(
            "RETRY LIMIT EXHAUSTED",
            CreateTransfer("DEMO-006", 1000m));

        // Scenario 7: Rollback after debit.

        simulator.ConfigureFailureAfterDebit();

        Execute(
            "ROLLBACK AFTER SOURCE DEBIT",
            CreateTransfer("DEMO-007", 10000m));

        // Scenario 8: Duplicate transaction.

        Execute(
            "DUPLICATE TRANSACTION",
            CreateTransfer("DEMO-003", 15000m));

        Console.WriteLine();
        Console.WriteLine(
            "========== TRANSACTION AUDIT HISTORY ==========");

        foreach (var transaction in transactions.GetAll())
        {
            Console.WriteLine(transaction);

            if (transaction.FailureReason is not null)
            {
                Console.WriteLine(
                    $"  Reason: {transaction.FailureReason}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("========== FINAL SUMMARY ==========");

        Console.WriteLine(
            $"Total transactions: {transactions.GetAll().Count}");

        Console.WriteLine(
            $"Completed: {transactions.GetByStatus(
                TransactionStatus.Completed).Count}");

        Console.WriteLine(
            $"Failed: {transactions.GetByStatus(
                TransactionStatus.Failed).Count}");

        Console.WriteLine(
            $"Rolled back: {transactions.GetByStatus(
                TransactionStatus.RolledBack).Count}");

        DisplayBalances();

        Transaction CreateTransfer(
            string reference,
            decimal amount)
        {
            return new Transaction(
                reference,
                TransactionType.Transfer,
                amount,
                source.Id,
                destination.Id);
        }

        void Execute(
            string scenario,
            Transaction transaction)
        {
            Console.WriteLine();
            Console.WriteLine($"========== {scenario} ==========");

            var result = service.Process(transaction);

            try
            {
                Console.ForegroundColor = result.IsSuccess
                    ? ConsoleColor.Green
                    : ConsoleColor.Yellow;

                Console.WriteLine($"Status: {result.Status}");
                Console.WriteLine($"Reference: {result.Reference}");
                Console.WriteLine($"Attempts: {result.Attempts}");
                Console.WriteLine($"Message: {result.Message}");

                if (result.ErrorCode is not null)
                {
                    Console.WriteLine(
                        $"Error code: {result.ErrorCode}");
                }
            }
            finally
            {
                Console.ResetColor();
            }

            DisplayBalances();
        }

        void DisplayBalances()
        {
            Console.WriteLine(
                $"Source balance: KES {source.Balance:N2}");

            Console.WriteLine(
                $"Destination balance: KES {destination.Balance:N2}");

            Console.WriteLine(
                $"Combined balance: KES " +
                $"{source.Balance + destination.Balance:N2}");
        }
    }
}