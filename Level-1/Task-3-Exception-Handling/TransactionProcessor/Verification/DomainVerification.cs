using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Models;

namespace TransactionProcessor.Verification;

internal static class DomainVerification
{
    public static int Run()
    {
        int passed = 0;
        int failed = 0;

        Console.WriteLine();
        Console.WriteLine("========== DOMAIN VERIFICATION ==========");
        Console.WriteLine();

        RunTest("Create account", () =>
        {
            var account = CreateAccount();

            Assert(account.Balance == 50000m);
            Assert(account.IsActive);
            Assert(account.Currency == "KES");
        });

        RunTest("Reject negative opening balance", () =>
        {
            ExpectException<ArgumentOutOfRangeException>(
                () => new Account("ACC001", "Test", -100m));
        });

        RunTest("Credit account", () =>
        {
            var account = CreateAccount();

            account.Credit(10000m);

            Assert(account.Balance == 60000m);
        });

        RunTest("Debit account", () =>
        {
            var account = CreateAccount();

            account.Debit(15000m);

            Assert(account.Balance == 35000m);
        });

        RunTest("Reject insufficient funds", () =>
        {
            var account = CreateAccount();

            ExpectException<InsufficientFundsException>(
                () => account.Debit(100000m));

            Assert(account.Balance == 50000m);
        });

        RunTest("Reject negative deposit", () =>
        {
            var account = CreateAccount();

            ExpectException<InvalidAmountException>(
                () => account.Credit(-100m));

            Assert(account.Balance == 50000m);
        });

        RunTest("Reject zero withdrawal", () =>
        {
            var account = CreateAccount();

            ExpectException<InvalidAmountException>(
                () => account.Debit(0m));
        });

        RunTest("Reject excessive decimal precision", () =>
        {
            var account = CreateAccount();

            ExpectException<InvalidAmountException>(
                () => account.Credit(10.123m));
        });

        RunTest("Reject inactive account operation", () =>
        {
            var account = CreateAccount();

            account.Deactivate();

            ExpectException<InvalidOperationException>(
                () => account.Credit(100m));

            Assert(account.Balance == 50000m);
        });

        RunTest("Reactivate account", () =>
        {
            var account = CreateAccount();

            account.Deactivate();
            account.Activate();
            account.Credit(500m);

            Assert(account.IsActive);
            Assert(account.Balance == 50500m);
        });

        RunTest("Create deposit transaction", () =>
        {
            var transaction = CreateDeposit();

            Assert(transaction.Type == TransactionType.Deposit);
            Assert(transaction.Status == TransactionStatus.Pending);
            Assert(transaction.Amount == 1000m);
        });

        RunTest("Create withdrawal transaction", () =>
        {
            var transaction = new Transaction(
                "TXN-W001",
                TransactionType.Withdrawal,
                1000m,
                sourceAccountId: Guid.NewGuid());

            Assert(transaction.SourceAccountId.HasValue);
            Assert(!transaction.DestinationAccountId.HasValue);
        });

        RunTest("Create transfer transaction", () =>
        {
            var transaction = new Transaction(
                "TXN-T001",
                TransactionType.Transfer,
                5000m,
                Guid.NewGuid(),
                Guid.NewGuid());

            Assert(transaction.Type == TransactionType.Transfer);
        });

        RunTest("Reject transfer to same account", () =>
        {
            Guid id = Guid.NewGuid();

            ExpectException<ArgumentException>(() =>
                new Transaction(
                    "TXN-T002",
                    TransactionType.Transfer,
                    5000m,
                    id,
                    id));
        });

        RunTest("Reject missing destination account", () =>
        {
            ExpectException<ArgumentException>(() =>
                new Transaction(
                    "TXN-D002",
                    TransactionType.Deposit,
                    1000m));
        });

        RunTest("Complete transaction lifecycle", () =>
        {
            var transaction = CreateDeposit();

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkCompleted();

            Assert(transaction.Status ==
                TransactionStatus.Completed);

            Assert(transaction.Attempts == 1);
            Assert(transaction.CompletedAt.HasValue);
        });

        RunTest("Reject invalid state transition", () =>
        {
            var transaction = CreateDeposit();

            ExpectException<InvalidTransactionStateException>(
                transaction.MarkCompleted);
        });

        RunTest("Mark transaction failed", () =>
        {
            var transaction = CreateDeposit();

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkFailed("Simulated failure");

            Assert(transaction.Status ==
                TransactionStatus.Failed);

            Assert(transaction.FailureReason ==
                "Simulated failure");
        });

        RunTest("Mark transaction rolled back", () =>
        {
            var transaction = CreateDeposit();

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkRolledBack("Changes reversed");

            Assert(transaction.Status ==
                TransactionStatus.RolledBack);
        });

        RunTest("Prevent completed transaction reprocessing", () =>
        {
            var transaction = CreateDeposit();

            transaction.MarkProcessing();
            transaction.RegisterAttempt();
            transaction.MarkCompleted();

            ExpectException<InvalidTransactionStateException>(
                transaction.MarkProcessing);
        });

        RunTest("Track multiple processing attempts", () =>
        {
            var transaction = CreateDeposit();

            transaction.MarkProcessing();

            transaction.RegisterAttempt();
            transaction.RegisterAttempt();
            transaction.RegisterAttempt();

            Assert(transaction.Attempts == 3);
        });

        RunTest("Normalize transaction reference", () =>
        {
            var transaction = new Transaction(
                " txn-001 ",
                TransactionType.Deposit,
                1000m,
                destinationAccountId: Guid.NewGuid());

            Assert(transaction.Reference == "TXN-001");
        });

        RunTest("Verify successful transaction result", () =>
        {
            var result = new TransactionResult(
                Guid.NewGuid(),
                "TXN-001",
                TransactionStatus.Completed,
                1000m,
                1,
                "Transaction completed.");

            Assert(result.IsSuccess);
        });

        RunTest("Verify failed transaction result", () =>
        {
            var result = new TransactionResult(
                Guid.NewGuid(),
                "TXN-002",
                TransactionStatus.Failed,
                1000m,
                1,
                "Insufficient funds.",
                "INSUFFICIENT_FUNDS");

            Assert(!result.IsSuccess);
            Assert(result.ErrorCode == "INSUFFICIENT_FUNDS");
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
                Console.WriteLine(exception.Message);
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

    private static Transaction CreateDeposit()
    {
        return new Transaction(
            "TXN-D001",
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