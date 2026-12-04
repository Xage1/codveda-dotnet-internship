using Serilog;
using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Models;
using TransactionProcessor.Repositories;
using TransactionProcessor.Services;

namespace TransactionProcessor.Verification;

internal static class InfrastructureVerification
{
    public static int Run()
    {
        int passed = 0;
        int failed = 0;

        using var logger = new LoggerConfiguration()
            .CreateLogger();

        Console.WriteLine();
        Console.WriteLine(
            "========== INFRASTRUCTURE VERIFICATION ==========");

        RunTest("Register account in repository", () =>
        {
            var repository = new InMemoryAccountRepository();
            var account = CreateAccount();

            repository.Add(account);

            Assert(repository.Exists(account.Id));
            Assert(repository.GetAll().Count == 1);
        });

        RunTest("Retrieve account by ID", () =>
        {
            var repository = new InMemoryAccountRepository();
            var account = CreateAccount();

            repository.Add(account);

            Assert(repository.GetById(account.Id) == account);
        });

        RunTest("Case-insensitive account number lookup", () =>
        {
            var repository = new InMemoryAccountRepository();
            var account = CreateAccount();

            repository.Add(account);

            Assert(
                repository.FindByAccountNumber("acc001") ==
                account);
        });

        RunTest("Reject duplicate account ID", () =>
        {
            var repository = new InMemoryAccountRepository();
            var account = CreateAccount();

            repository.Add(account);

            ExpectException<InvalidOperationException>(
                () => repository.Add(account));

            Assert(repository.GetAll().Count == 1);
        });

        RunTest("Reject duplicate account number", () =>
        {
            var repository = new InMemoryAccountRepository();

            repository.Add(CreateAccount());

            ExpectException<InvalidOperationException>(() =>
                repository.Add(
                    new Account("acc001", "Duplicate")));

            Assert(repository.GetAll().Count == 1);
        });

        RunTest("Handle missing account", () =>
        {
            var repository = new InMemoryAccountRepository();

            ExpectException<AccountNotFoundException>(
                () => repository.GetById(Guid.NewGuid()));
        });

        RunTest("Register transaction", () =>
        {
            var repository =
                new InMemoryTransactionRepository();

            var transaction = CreateTransaction();

            repository.Add(transaction);

            Assert(repository.GetAll().Count == 1);

            Assert(
                repository.GetById(transaction.Id) ==
                transaction);
        });

        RunTest("Find normalized transaction reference", () =>
        {
            var repository =
                new InMemoryTransactionRepository();

            var transaction = CreateTransaction();

            repository.Add(transaction);

            Assert(
                repository.FindByReference(" txn-001 ") ==
                transaction);
        });

        RunTest("Reject duplicate transaction reference", () =>
        {
            var repository =
                new InMemoryTransactionRepository();

            repository.Add(CreateTransaction());

            ExpectException<DuplicateTransactionException>(
                () => repository.Add(CreateTransaction()));

            Assert(repository.GetAll().Count == 1);
        });

        RunTest("Filter transactions by account", () =>
        {
            var repository =
                new InMemoryTransactionRepository();

            Guid accountId = Guid.NewGuid();

            repository.Add(new Transaction(
                "TXN-A",
                TransactionType.Deposit,
                1000m,
                destinationAccountId: accountId));

            repository.Add(new Transaction(
                "TXN-B",
                TransactionType.Withdrawal,
                500m,
                sourceAccountId: accountId));

            repository.Add(new Transaction(
                "TXN-C",
                TransactionType.Deposit,
                100m,
                destinationAccountId: Guid.NewGuid()));

            Assert(repository.GetByAccount(accountId).Count == 2);
        });

        RunTest("Filter transactions by status", () =>
        {
            var repository =
                new InMemoryTransactionRepository();

            var transaction = CreateTransaction();

            repository.Add(transaction);

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkCompleted();

            Assert(repository.GetByStatus(
                TransactionStatus.Completed).Count == 1);

            Assert(repository.GetByStatus(
                TransactionStatus.Pending).Count == 0);
        });

        RunTest("Create account through service", () =>
        {
            var service = new AccountService(
                new InMemoryAccountRepository(),
                logger);

            var account = service.CreateAccount(
                "ACC001",
                "Demo Account",
                50000m);

            Assert(account.Balance == 50000m);
            Assert(service.GetAllAccounts().Count == 1);
        });

        RunTest("Activate and deactivate through service", () =>
        {
            var service = new AccountService(
                new InMemoryAccountRepository(),
                logger);

            var account = service.CreateAccount(
                "ACC001",
                "Demo Account");

            service.DeactivateAccount(account.Id);

            Assert(!account.IsActive);

            service.ActivateAccount(account.Id);

            Assert(account.IsActive);
        });

        RunTest("Simulate deterministic transient failures", () =>
        {
            var simulator = new FailureSimulator();

            simulator.ConfigureTransientFailures(2);

            ExpectException<TransientServiceException>(
                simulator.BeforeExecution);

            ExpectException<TransientServiceException>(
                simulator.BeforeExecution);

            simulator.BeforeExecution();

            Assert(simulator.RemainingTransientFailures == 0);
        });

        RunTest("Simulate one-time failure after debit", () =>
        {
            var simulator = new FailureSimulator();

            simulator.ConfigureFailureAfterDebit();

            ExpectException<InvalidOperationException>(
                simulator.AfterDebit);

            simulator.AfterDebit();
        });

        RunTest("Retry succeeds on first attempt", () =>
        {
            var retry = CreateRetryService();
            int attempts = 0;

            int result = retry.Execute(
                () => 42,
                () => attempts++);

            Assert(result == 42);
            Assert(attempts == 1);
        });

        RunTest("Recover after two transient failures", () =>
        {
            var retry = CreateRetryService();
            var simulator = new FailureSimulator();

            simulator.ConfigureTransientFailures(2);

            int attempts = 0;

            int result = retry.Execute(() =>
            {
                simulator.BeforeExecution();

                return 100;
            },
            () => attempts++);

            Assert(result == 100);
            Assert(attempts == 3);
        });

        RunTest("Enforce maximum retry attempts", () =>
        {
            var retry = CreateRetryService();
            var simulator = new FailureSimulator();

            simulator.ConfigureTransientFailures(5);

            int attempts = 0;

            ExpectException<TransientServiceException>(() =>
                retry.Execute(() =>
                {
                    simulator.BeforeExecution();

                    return true;
                },
                () => attempts++));

            Assert(attempts == 3);
            Assert(simulator.RemainingTransientFailures == 2);
        });

        RunTest("Do not retry invalid amounts", () =>
        {
            var retry = CreateRetryService();

            int attempts = 0;

            ExpectException<InvalidAmountException>(() =>
                retry.Execute<bool>(
                    () => throw new InvalidAmountException(-100m),
                    () => attempts++));

            Assert(attempts == 1);
        });

        RunTest("Do not retry insufficient funds", () =>
        {
            var retry = CreateRetryService();
            var account = CreateAccount();

            int attempts = 0;

            ExpectException<InsufficientFundsException>(() =>
                retry.Execute(() =>
                {
                    account.Debit(100000m);

                    return true;
                },
                () => attempts++));

            Assert(attempts == 1);
            Assert(account.Balance == 50000m);
        });

        RunTest("Do not retry unexpected exceptions", () =>
        {
            var retry = CreateRetryService();

            int attempts = 0;

            ExpectException<InvalidOperationException>(() =>
                retry.Execute<bool>(
                    () => throw new InvalidOperationException(
                        "Unexpected failure"),
                    () => attempts++));

            Assert(attempts == 1);
        });

        RunTest("Reset failure simulator", () =>
        {
            var simulator = new FailureSimulator();

            simulator.ConfigureTransientFailures(5);
            simulator.ConfigureFailureAfterDebit();

            simulator.Reset();

            simulator.BeforeExecution();
            simulator.AfterDebit();

            Assert(simulator.RemainingTransientFailures == 0);
        });

        Console.WriteLine();
        Console.WriteLine("========== TEST SUMMARY ==========");
        Console.WriteLine($"Total tests: {passed + failed}");
        Console.WriteLine($"Passed: {passed}");
        Console.WriteLine($"Failed: {failed}");

        return failed == 0 ? 0 : 1;

        RetryService CreateRetryService()
        {
            return new RetryService(
                logger,
                maxAttempts: 3,
                initialDelay: TimeSpan.Zero);
        }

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

    private static Account CreateAccount()
    {
        return new Account(
            "ACC001",
            "Demo Account",
            50000m);
    }

    private static Transaction CreateTransaction()
    {
        return new Transaction(
            "TXN-001",
            TransactionType.Deposit,
            1000m,
            destinationAccountId: Guid.NewGuid());
    }

    private static void Assert(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException(
                "Assertion failed.");
        }
    }

    private static void ExpectException<TException>(
        Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException(
            $"Expected exception: {typeof(TException).Name}");
    }
}