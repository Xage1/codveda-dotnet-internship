using Serilog;
using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Interfaces;
using TransactionProcessor.Models;
using TransactionProcessor.Services;
using TransactionProcessor.Utilities;

namespace TransactionProcessor.Presentation;

internal sealed class TransactionConsole
{
    private readonly AccountService _accountService;
    private readonly ITransactionService _transactionService;
    private readonly ITransactionRepository _transactions;
    private readonly FailureSimulator _simulator;
    private readonly ILogger _logger;

    public TransactionConsole(
        AccountService accountService,
        ITransactionService transactionService,
        ITransactionRepository transactions,
        FailureSimulator simulator,
        ILogger logger)
    {
        _accountService = accountService;
        _transactionService = transactionService;
        _transactions = transactions;
        _simulator = simulator;
        _logger = logger.ForContext<TransactionConsole>();
    }

    public void Run()
    {
        _logger.Information("Interactive console started.");

        try
        {
            while (true)
            {
                DisplayMenu();

                int choice = InputValidator.ReadInteger(
                    "Select an option: ", 0, 14);

                if (choice == 0)
                {
                    InputValidator.WriteSuccess(
                        "Thank you for using Transaction Processor.");
                    return;
                }

                try
                {
                    ExecuteOption(choice);
                }
                catch (TransactionException exception)
                {
                    InputValidator.WriteError(exception.Message);

                    _logger.Warning(
                        exception,
                        "Console operation rejected. ErrorCode: {ErrorCode}",
                        exception.ErrorCode);
                }
                catch (ArgumentException exception)
                {
                    InputValidator.WriteError(exception.Message);
                    _logger.Warning(exception, "Invalid arguments.");
                }
                catch (InvalidOperationException exception)
                {
                    InputValidator.WriteError(exception.Message);
                    _logger.Warning(exception, "Invalid operation.");
                }
                catch (OverflowException exception)
                {
                    InputValidator.WriteError(
                        "The requested amount exceeds the supported range.");

                    _logger.Warning(exception, "Numeric overflow.");
                }
                finally
                {
                    Console.WriteLine();
                }
            }
        }
        catch (EndOfStreamException)
        {
            _logger.Information("Console input stream closed.");

            InputValidator.WriteInformation(
                "Input stream closed. Exiting application.");
        }
        finally
        {
            _simulator.Reset();
            _logger.Information("Interactive console finished.");
        }
    }

    private void ExecuteOption(int choice)
    {
        switch (choice)
        {
            case 1: CreateAccount(); break;
            case 2: ViewAccounts(); break;
            case 3: FindAccount(); break;
            case 4: ChangeAccountStatus(); break;
            case 5: Deposit(); break;
            case 6: Withdraw(); break;
            case 7: Transfer(); break;
            case 8: ViewTransactionHistory(); break;
            case 9: SearchTransaction(); break;
            case 10: FilterTransactions(); break;
            case 11: DisplayFinancialSummary(); break;
            case 12: ConfigureTransientFailures(); break;
            case 13: ConfigureRollback(); break;
            case 14: ResetFailureConfiguration(); break;
        }
    }

    private static void DisplayMenu()
    {
        Console.WriteLine();
        Console.WriteLine("=====================================");
        Console.WriteLine("   RESILIENT TRANSACTION PROCESSOR");
        Console.WriteLine("   Codveda .NET Internship");
        Console.WriteLine("=====================================");

        Console.WriteLine("\nACCOUNT MANAGEMENT");
        Console.WriteLine(" 1. Create account");
        Console.WriteLine(" 2. View all accounts");
        Console.WriteLine(" 3. Find account");
        Console.WriteLine(" 4. Activate / deactivate account");

        Console.WriteLine("\nTRANSACTION OPERATIONS");
        Console.WriteLine(" 5. Deposit funds");
        Console.WriteLine(" 6. Withdraw funds");
        Console.WriteLine(" 7. Transfer funds");

        Console.WriteLine("\nAUDIT AND REPORTING");
        Console.WriteLine(" 8. View transaction history");
        Console.WriteLine(" 9. Search transaction reference");
        Console.WriteLine("10. Filter transactions by status");
        Console.WriteLine("11. Financial summary");

        Console.WriteLine("\nFAILURE SIMULATION");
        Console.WriteLine("12. Configure transient failures");
        Console.WriteLine("13. Simulate transfer rollback");
        Console.WriteLine("14. Reset failure configuration");

        Console.WriteLine("\n 0. Exit application");
        Console.WriteLine("=====================================");
    }

    private void CreateAccount()
    {
        DisplayHeading("CREATE ACCOUNT");

        string number = InputValidator.ReadRequiredString(
            "Account number: ");

        string holder = InputValidator.ReadRequiredString(
            "Account holder: ");

        decimal balance = InputValidator.ReadAmount(
            "Opening balance (KES): ", allowZero: true);

        var account = _accountService.CreateAccount(
            number, holder, balance);

        InputValidator.WriteSuccess(
            "Account created successfully.");

        DisplayAccount(account);
    }

    private void ViewAccounts()
    {
        DisplayHeading("ALL ACCOUNTS");

        var accounts = _accountService.GetAllAccounts();

        if (accounts.Count == 0)
            InputValidator.WriteWarning("No accounts available.");

        foreach (var account in accounts)
            Console.WriteLine(account);

        Console.WriteLine($"Total accounts: {accounts.Count}");
    }

    private void FindAccount()
    {
        DisplayHeading("FIND ACCOUNT");

        var account = SelectAccount("Account number: ");

        DisplayAccount(account);
        DisplayTransactions(
            _transactions.GetByAccount(account.Id));
    }

    private void ChangeAccountStatus()
    {
        DisplayHeading("CHANGE ACCOUNT STATUS");

        var account = SelectAccount("Account number: ");

        string action = account.IsActive
            ? "Deactivate"
            : "Activate";

        if (!InputValidator.ReadConfirmation(
            $"{action} account {account.AccountNumber}?"))
        {
            InputValidator.WriteWarning("Operation cancelled.");
            return;
        }

        if (account.IsActive)
            _accountService.DeactivateAccount(account.Id);
        else
            _accountService.ActivateAccount(account.Id);

        InputValidator.WriteSuccess(
            "Account status updated successfully.");

        DisplayAccount(account);
    }

    private void Deposit()
    {
        DisplayHeading("DEPOSIT FUNDS");

        var destination = SelectAccount(
            "Destination account number: ");

        decimal amount = InputValidator.ReadAmount(
            "Deposit amount (KES): ");

        var transaction = new Transaction(
            ReadReference(),
            TransactionType.Deposit,
            amount,
            destinationAccountId: destination.Id,
            description: ReadDescription());

        ProcessTransaction(transaction);
    }

    private void Withdraw()
    {
        DisplayHeading("WITHDRAW FUNDS");

        var source = SelectAccount(
            "Source account number: ");

        decimal amount = InputValidator.ReadAmount(
            "Withdrawal amount (KES): ");

        var transaction = new Transaction(
            ReadReference(),
            TransactionType.Withdrawal,
            amount,
            sourceAccountId: source.Id,
            description: ReadDescription());

        ProcessTransaction(transaction);
    }

    private void Transfer()
    {
        DisplayHeading("TRANSFER FUNDS");

        var source = SelectAccount(
            "Source account number: ");

        var destination = SelectAccount(
            "Destination account number: ");

        if (source.Id == destination.Id)
            throw new ArgumentException(
                "Source and destination accounts must be different.");

        decimal amount = InputValidator.ReadAmount(
            "Transfer amount (KES): ");

        var transaction = new Transaction(
            ReadReference(),
            TransactionType.Transfer,
            amount,
            source.Id,
            destination.Id,
            ReadDescription());

        ProcessTransaction(transaction);
    }

    private void ProcessTransaction(Transaction transaction)
    {
        Console.WriteLine();
        Console.WriteLine($"Reference: {transaction.Reference}");
        Console.WriteLine($"Type: {transaction.Type}");
        Console.WriteLine($"Amount: KES {transaction.Amount:N2}");

        if (!InputValidator.ReadConfirmation(
            "Confirm transaction?"))
        {
            InputValidator.WriteWarning("Transaction cancelled.");
            return;
        }

        var result = _transactionService.Process(transaction);

        if (result.IsSuccess)
            InputValidator.WriteSuccess(
                "Transaction completed successfully.");
        else
            InputValidator.WriteWarning(
                $"Transaction result: {result.Status}");

        Console.WriteLine($"Reference: {result.Reference}");
        Console.WriteLine($"Status: {result.Status}");
        Console.WriteLine($"Attempts: {result.Attempts}");
        Console.WriteLine($"Message: {result.Message}");

        if (result.ErrorCode is not null)
            Console.WriteLine($"Error code: {result.ErrorCode}");

        if (transaction.SourceAccountId.HasValue)
        {
            var source = _accountService.GetAccount(
                transaction.SourceAccountId.Value);

            Console.WriteLine(
                $"Source balance: KES {source.Balance:N2}");
        }

        if (transaction.DestinationAccountId.HasValue)
        {
            var destination = _accountService.GetAccount(
                transaction.DestinationAccountId.Value);

            Console.WriteLine(
                $"Destination balance: KES {destination.Balance:N2}");
        }
    }

    private void ViewTransactionHistory()
    {
        DisplayHeading("TRANSACTION HISTORY");
        DisplayTransactions(_transactions.GetAll());
    }

    private void SearchTransaction()
    {
        DisplayHeading("SEARCH TRANSACTION");

        string reference = InputValidator.ReadRequiredString(
            "Transaction reference: ");

        var transaction =
            _transactions.FindByReference(reference);

        if (transaction is null)
        {
            InputValidator.WriteWarning("Transaction not found.");
            return;
        }

        DisplayTransaction(transaction);
    }

    private void FilterTransactions()
    {
        DisplayHeading("FILTER TRANSACTIONS");

        foreach (var status in Enum.GetValues<TransactionStatus>())
            Console.WriteLine($"{(int)status}. {status}");

        int selection = InputValidator.ReadInteger(
            "Select status: ", 1, 5);

        DisplayTransactions(
            _transactions.GetByStatus(
                (TransactionStatus)selection));
    }

    private void DisplayFinancialSummary()
    {
        DisplayHeading("FINANCIAL SUMMARY");

        var accounts = _accountService.GetAllAccounts();
        var transactions = _transactions.GetAll();

        var completed = transactions
            .Where(t => t.Status == TransactionStatus.Completed)
            .ToList();

        decimal deposits = completed
            .Where(t => t.Type == TransactionType.Deposit)
            .Sum(t => t.Amount);

        decimal withdrawals = completed
            .Where(t => t.Type == TransactionType.Withdrawal)
            .Sum(t => t.Amount);

        decimal transfers = completed
            .Where(t => t.Type == TransactionType.Transfer)
            .Sum(t => t.Amount);

        Console.WriteLine($"Total accounts: {accounts.Count}");
        Console.WriteLine($"Active accounts: {accounts.Count(a => a.IsActive)}");
        Console.WriteLine($"Inactive accounts: {accounts.Count(a => !a.IsActive)}");
        Console.WriteLine($"Combined balance: KES {accounts.Sum(a => a.Balance):N2}");

        Console.WriteLine();
        Console.WriteLine($"Completed deposits: KES {deposits:N2}");
        Console.WriteLine($"Completed withdrawals: KES {withdrawals:N2}");
        Console.WriteLine($"Completed transfers: KES {transfers:N2}");

        Console.WriteLine();
        Console.WriteLine($"Total transactions: {transactions.Count}");
        Console.WriteLine($"Completed: {completed.Count}");

        Console.WriteLine($"Failed: {transactions.Count(t =>
            t.Status == TransactionStatus.Failed)}");

        Console.WriteLine($"Rolled back: {transactions.Count(t =>
            t.Status == TransactionStatus.RolledBack)}");

        double successRate = transactions.Count == 0
            ? 0
            : (double)completed.Count / transactions.Count * 100;

        Console.WriteLine($"Success rate: {successRate:F2}%");
    }

    private void ConfigureTransientFailures()
    {
        DisplayHeading("CONFIGURE TRANSIENT FAILURES");

        Console.WriteLine("1-2 failures: recovery within retry limit.");
        Console.WriteLine("3 or more failures: retry exhaustion.");

        int count = InputValidator.ReadInteger(
            "Number of simulated failures: ", 0, 10);

        _simulator.ConfigureTransientFailures(count);

        InputValidator.WriteSuccess(
            $"Configured {count} transient failures.");

        _logger.Information(
            "Transient failure simulation configured. Count: {Count}",
            count);
    }

    private void ConfigureRollback()
    {
        DisplayHeading("CONFIGURE TRANSFER ROLLBACK");

        if (!InputValidator.ReadConfirmation(
            "Simulate a failure after debit on the next transfer?"))
            return;

        _simulator.ConfigureFailureAfterDebit();

        InputValidator.WriteWarning(
            "Rollback simulation enabled.");

        InputValidator.WriteInformation(
            "Execute a valid transfer next. Other processed " +
            "transactions will clear the configuration.");

        _logger.Information(
            "Post-debit failure simulation enabled.");
    }

    private void ResetFailureConfiguration()
    {
        _simulator.Reset();

        InputValidator.WriteSuccess(
            "Failure simulation configuration cleared.");

        _logger.Information(
            "Failure simulation configuration reset.");
    }

    private Account SelectAccount(string prompt)
    {
        string number =
            InputValidator.ReadRequiredString(prompt);

        return _accountService.FindByAccountNumber(number)
            ?? throw new InvalidOperationException(
                $"Account '{number}' was not found.");
    }

    private static string ReadReference()
    {
        string reference = InputValidator.ReadOptionalString(
            "Reference (Enter to generate automatically): ");

        return string.IsNullOrWhiteSpace(reference)
            ? $"TXN-{Guid.NewGuid():N}".ToUpperInvariant()
            : reference;
    }

    private static string ReadDescription()
        => InputValidator.ReadOptionalString(
            "Description (optional): ");

    private static void DisplayAccount(Account account)
    {
        Console.WriteLine($"Account ID: {account.Id}");
        Console.WriteLine($"Account number: {account.AccountNumber}");
        Console.WriteLine($"Account holder: {account.AccountHolder}");
        Console.WriteLine($"Balance: KES {account.Balance:N2}");
        Console.WriteLine($"Status: {(account.IsActive ? "Active" : "Inactive")}");
        Console.WriteLine($"Created: {account.CreatedAt:u}");
        Console.WriteLine($"Updated: {account.UpdatedAt:u}");
    }

    private static void DisplayTransactions(
        IReadOnlyList<Transaction> transactions)
    {
        if (transactions.Count == 0)
        {
            InputValidator.WriteWarning("No transactions found.");
            return;
        }

        foreach (var transaction in transactions)
            Console.WriteLine(transaction);

        Console.WriteLine($"Total records: {transactions.Count}");
    }

    private static void DisplayTransaction(Transaction transaction)
    {
        Console.WriteLine($"ID: {transaction.Id}");
        Console.WriteLine($"Reference: {transaction.Reference}");
        Console.WriteLine($"Type: {transaction.Type}");
        Console.WriteLine($"Status: {transaction.Status}");
        Console.WriteLine($"Amount: KES {transaction.Amount:N2}");
        Console.WriteLine($"Source: {transaction.SourceAccountId}");
        Console.WriteLine($"Destination: {transaction.DestinationAccountId}");
        Console.WriteLine($"Description: {transaction.Description}");
        Console.WriteLine($"Attempts: {transaction.Attempts}");
        Console.WriteLine($"Created: {transaction.CreatedAt:u}");
        Console.WriteLine($"Updated: {transaction.UpdatedAt:u}");

        if (transaction.CompletedAt.HasValue)
            Console.WriteLine(
                $"Completed: {transaction.CompletedAt.Value:u}");

        if (transaction.FailureReason is not null)
            Console.WriteLine(
                $"Failure reason: {transaction.FailureReason}");
    }

    private static void DisplayHeading(string heading)
    {
        Console.WriteLine();
        Console.WriteLine($"========== {heading} ==========");
    }
}
