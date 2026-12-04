
using Serilog;
using TransactionProcessor.Enums;
using TransactionProcessor.Models;
using TransactionProcessor.Repositories;
using TransactionProcessor.Services;

namespace TransactionProcessor.Verification;

internal static class TransactionVerification
{
    public static int Run()
    {
        int passed = 0;
        int failed = 0;

        using var logger = new LoggerConfiguration()
            .CreateLogger();

        Console.WriteLine();
        Console.WriteLine(
            "========== TRANSACTION ENGINE VERIFICATION ==========");

        RunTest("Process successful deposit", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = new Transaction(
                "TXN-001",
                TransactionType.Deposit,
                10000m,
                destinationAccountId: env.Source.Id);

            var result = env.Service.Process(transaction);

            Assert(result.IsSuccess);
            Assert(env.Source.Balance == 60000m);
            Assert(result.Attempts == 1);
        });

        RunTest("Process successful withdrawal", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = new Transaction(
                "TXN-002",
                TransactionType.Withdrawal,
                15000m,
                sourceAccountId: env.Source.Id);

            var result = env.Service.Process(transaction);

            Assert(result.IsSuccess);
            Assert(env.Source.Balance == 35000m);
        });

        RunTest("Process successful transfer", () =>
        {
            var env = CreateEnvironment(logger);

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(result.IsSuccess);
            Assert(env.Source.Balance == 35000m);
            Assert(env.Destination.Balance == 35000m);
        });

        RunTest("Preserve combined transfer balance", () =>
        {
            var env = CreateEnvironment(logger);

            decimal before =
                env.Source.Balance +
                env.Destination.Balance;

            env.Service.Process(CreateTransfer(env));

            decimal after =
                env.Source.Balance +
                env.Destination.Balance;

            Assert(before == after);
        });

        RunTest("Reject insufficient withdrawal funds", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = new Transaction(
                "TXN-003",
                TransactionType.Withdrawal,
                100000m,
                sourceAccountId: env.Source.Id);

            var result = env.Service.Process(transaction);

            Assert(!result.IsSuccess);
            Assert(result.ErrorCode == "INSUFFICIENT_FUNDS");
            Assert(result.Status == TransactionStatus.Failed);
            Assert(env.Source.Balance == 50000m);
        });

        RunTest("Reject insufficient transfer funds", () =>
        {
            var env = CreateEnvironment(logger);

            var result = env.Service.Process(
                CreateTransfer(env, amount: 100000m));

            Assert(!result.IsSuccess);
            Assert(env.Source.Balance == 50000m);
            Assert(env.Destination.Balance == 20000m);
        });

        RunTest("Reject missing source account", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = new Transaction(
                "TXN-004",
                TransactionType.Withdrawal,
                1000m,
                sourceAccountId: Guid.NewGuid());

            var result = env.Service.Process(transaction);

            Assert(result.ErrorCode == "ACCOUNT_NOT_FOUND");
            Assert(result.Status == TransactionStatus.Failed);
        });

        RunTest("Reject missing destination account", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = new Transaction(
                "TXN-005",
                TransactionType.Transfer,
                1000m,
                env.Source.Id,
                Guid.NewGuid());

            var result = env.Service.Process(transaction);

            Assert(result.ErrorCode == "ACCOUNT_NOT_FOUND");
            Assert(env.Source.Balance == 50000m);
        });

        RunTest("Reject inactive source account", () =>
        {
            var env = CreateEnvironment(logger);

            env.Source.Deactivate();

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(!result.IsSuccess);
            Assert(env.Source.Balance == 50000m);
            Assert(env.Destination.Balance == 20000m);
        });

        RunTest("Reject inactive destination account", () =>
        {
            var env = CreateEnvironment(logger);

            env.Destination.Deactivate();

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(!result.IsSuccess);
            Assert(env.Source.Balance == 50000m);
            Assert(env.Destination.Balance == 20000m);
        });

        RunTest("Prevent duplicate transaction execution", () =>
        {
            var env = CreateEnvironment(logger);

            var first = env.Service.Process(
                CreateTransfer(env));

            var second = env.Service.Process(
                CreateTransfer(env));

            Assert(first.IsSuccess);
            Assert(!second.IsSuccess);

            Assert(second.ErrorCode ==
                "DUPLICATE_TRANSACTION");

            Assert(env.Source.Balance == 35000m);
            Assert(env.Destination.Balance == 35000m);
            Assert(env.Transactions.GetAll().Count == 1);
        });

        RunTest("Preserve original transaction on duplicate", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = CreateTransfer(env);

            env.Service.Process(transaction);

            var duplicate = env.Service.Process(transaction);

            Assert(!duplicate.IsSuccess);

            Assert(transaction.Status ==
                TransactionStatus.Completed);

            Assert(env.Transactions.GetAll().Count == 1);
        });

        RunTest("Recover from one transient failure", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureTransientFailures(1);

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(result.IsSuccess);
            Assert(result.Attempts == 2);
            Assert(env.Source.Balance == 35000m);
        });

        RunTest("Recover from two transient failures", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureTransientFailures(2);

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(result.IsSuccess);
            Assert(result.Attempts == 3);

            Assert(env.Source.Balance == 35000m);
            Assert(env.Destination.Balance == 35000m);
        });

        RunTest("Reject exhausted retry attempts", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureTransientFailures(5);

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(!result.IsSuccess);
            Assert(result.Attempts == 3);

            Assert(result.ErrorCode ==
                "TRANSIENT_SERVICE_FAILURE");

            Assert(env.Source.Balance == 50000m);
            Assert(env.Destination.Balance == 20000m);
        });

        RunTest("Rollback failure after source debit", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureFailureAfterDebit();

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(!result.IsSuccess);

            Assert(result.Status ==
                TransactionStatus.RolledBack);

            Assert(env.Source.Balance == 50000m);
            Assert(env.Destination.Balance == 20000m);
        });

        RunTest("Preserve total balance after rollback", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureFailureAfterDebit();

            env.Service.Process(CreateTransfer(env));

            Assert(
                env.Source.Balance +
                env.Destination.Balance == 70000m);
        });

        RunTest("Do not retry post-debit failure", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureFailureAfterDebit();

            var result = env.Service.Process(
                CreateTransfer(env));

            Assert(result.Attempts == 1);

            Assert(result.Status ==
                TransactionStatus.RolledBack);
        });

        RunTest("Recover after previous rolled-back transaction", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureFailureAfterDebit();

            var first = env.Service.Process(
                CreateTransfer(env, "TXN-FIRST"));

            var second = env.Service.Process(
                CreateTransfer(env, "TXN-SECOND"));

            Assert(first.Status ==
                TransactionStatus.RolledBack);

            Assert(second.IsSuccess);
            Assert(env.Source.Balance == 35000m);
            Assert(env.Destination.Balance == 35000m);
        });

        RunTest("Reject destination balance overflow", () =>
        {
            var env = CreateEnvironment(logger);

            var largeAccount = new Account(
                "ACC003",
                "Overflow Test Account",
                decimal.MaxValue);

            env.Accounts.Add(largeAccount);

            var transaction = new Transaction(
                "TXN-OVERFLOW",
                TransactionType.Transfer,
                1000m,
                env.Source.Id,
                largeAccount.Id);

            var result = env.Service.Process(transaction);

            Assert(!result.IsSuccess);
            Assert(result.ErrorCode == "BALANCE_OVERFLOW");

            Assert(env.Source.Balance == 50000m);
            Assert(largeAccount.Balance == decimal.MaxValue);
        });

        RunTest("Store completed transaction audit record", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = CreateTransfer(env);

            env.Service.Process(transaction);

            var stored = env.Transactions.GetById(
                transaction.Id);

            Assert(stored.Status ==
                TransactionStatus.Completed);

            Assert(stored.CompletedAt.HasValue);
        });

        RunTest("Store failed transaction audit record", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = CreateTransfer(
                env,
                amount: 100000m);

            env.Service.Process(transaction);

            var stored = env.Transactions.GetById(
                transaction.Id);

            Assert(stored.Status ==
                TransactionStatus.Failed);

            Assert(!string.IsNullOrWhiteSpace(
                stored.FailureReason));
        });

        RunTest("Store rolled-back transaction audit record", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureFailureAfterDebit();

            var transaction = CreateTransfer(env);

            env.Service.Process(transaction);

            var stored = env.Transactions.GetById(
                transaction.Id);

            Assert(stored.Status ==
                TransactionStatus.RolledBack);

            Assert(!string.IsNullOrWhiteSpace(
                stored.FailureReason));
        });

        RunTest("Filter transaction history by status", () =>
        {
            var env = CreateEnvironment(logger);

            env.Service.Process(
                CreateTransfer(env, "TXN-SUCCESS"));

            env.Service.Process(
                CreateTransfer(
                    env,
                    "TXN-FAILURE",
                    100000m));

            Assert(env.Transactions.GetByStatus(
                TransactionStatus.Completed).Count == 1);

            Assert(env.Transactions.GetByStatus(
                TransactionStatus.Failed).Count == 1);
        });

        RunTest("Retrieve transaction history by account", () =>
        {
            var env = CreateEnvironment(logger);

            env.Service.Process(
                CreateTransfer(env, "TXN-A"));

            env.Service.Process(
                CreateTransfer(env, "TXN-B", 5000m));

            Assert(env.Transactions.GetByAccount(
                env.Source.Id).Count == 2);

            Assert(env.Transactions.GetByAccount(
                env.Destination.Id).Count == 2);
        });

        RunTest("Reject previously completed unregistered transaction", () =>
        {
            var env = CreateEnvironment(logger);

            var transaction = CreateTransfer(env);

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkCompleted();

            var result = env.Service.Process(transaction);

            Assert(!result.IsSuccess);

            Assert(result.ErrorCode ==
                "INVALID_TRANSACTION_STATE");

            Assert(env.Source.Balance == 50000m);
            Assert(env.Transactions.GetAll().Count == 0);
        });

        RunTest("Reset failure configuration after request", () =>
        {
            var env = CreateEnvironment(logger);

            env.Simulator.ConfigureTransientFailures(5);

            var first = env.Service.Process(
                CreateTransfer(env, "TXN-FAIL"));

            var second = env.Service.Process(
                CreateTransfer(env, "TXN-RECOVER"));

            Assert(!first.IsSuccess);
            Assert(second.IsSuccess);
            Assert(second.Attempts == 1);
        });

        Console.WriteLine();
        Console.WriteLine("========== TEST SUMMARY ==========");
        Console.WriteLine($"Total tests: {passed + failed}");
        Console.WriteLine($"Passed: {passed}");
        Console.WriteLine($"Failed: {failed}");

        return failed == 0 ? 0 : 1;

        void RunTest(string name, Action test)
        {
            try
            {
                test();

                passed++;

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception exception)
            {
                failed++;

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] {name}");
                Console.WriteLine(exception);
            }
            finally
            {
                Console.ResetColor();
            }
        }
    }

    private static TestEnvironment CreateEnvironment(
        ILogger logger)
    {
        var accounts = new InMemoryAccountRepository();

        var transactions =
            new InMemoryTransactionRepository();

        var simulator = new FailureSimulator();

        var retry = new RetryService(
            logger,
            maxAttempts: 3,
            initialDelay: TimeSpan.Zero);

        var source = new Account(
            "ACC001",
            "Source Account",
            50000m);

        var destination = new Account(
            "ACC002",
            "Destination Account",
            20000m);

        accounts.Add(source);
        accounts.Add(destination);

        var service = new TransactionService(
            accounts,
            transactions,
            retry,
            simulator,
            logger);

        return new TestEnvironment(
            accounts,
            transactions,
            simulator,
            service,
            source,
            destination);
    }

    private static Transaction CreateTransfer(
        TestEnvironment environment,
        string reference = "TXN-TRANSFER",
        decimal amount = 15000m)
    {
        return new Transaction(
            reference,
            TransactionType.Transfer,
            amount,
            environment.Source.Id,
            environment.Destination.Id);
    }

    private static void Assert(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                "Assertion failed.");
        }
    }

    private sealed record TestEnvironment(
        InMemoryAccountRepository Accounts,
        InMemoryTransactionRepository Transactions,
        FailureSimulator Simulator,
        TransactionService Service,
        Account Source,
        Account Destination);
}