
using Serilog;
using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Interfaces;
using TransactionProcessor.Models;

namespace TransactionProcessor.Services;

internal sealed class TransactionService
    : ITransactionService
{
    private readonly IAccountRepository _accounts;
    private readonly ITransactionRepository _transactions;
    private readonly RetryService _retryService;
    private readonly FailureSimulator _failureSimulator;
    private readonly ILogger _logger;

    public TransactionService(
        IAccountRepository accounts,
        ITransactionRepository transactions,
        RetryService retryService,
        FailureSimulator failureSimulator,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(retryService);
        ArgumentNullException.ThrowIfNull(failureSimulator);
        ArgumentNullException.ThrowIfNull(logger);

        _accounts = accounts;
        _transactions = transactions;
        _retryService = retryService;
        _failureSimulator = failureSimulator;

        _logger = logger.ForContext<TransactionService>();
    }

    public TransactionResult Process(
        Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var logger = _logger
            .ForContext("TransactionId", transaction.Id)
            .ForContext("Reference", transaction.Reference)
            .ForContext("TransactionType", transaction.Type)
            .ForContext("Amount", transaction.Amount);

        Account? source = null;
        Account? destination = null;

        bool sourceDebited = false;
        bool destinationCredited = false;
        bool registered = false;

        try
        {
            logger.Information(
                "Transaction processing requested.");

            if (_transactions.ReferenceExists(
                transaction.Reference))
            {
                throw new DuplicateTransactionException(
                    transaction.Reference);
            }

            if (transaction.Status != TransactionStatus.Pending)
            {
                throw new InvalidTransactionStateException(
                    transaction.Status,
                    TransactionStatus.Processing);
            }

            _transactions.Add(transaction);

            registered = true;

            transaction.MarkProcessing();

            // Resolve and validate accounts before modifying balances.

            if (transaction.SourceAccountId.HasValue)
            {
                source = _accounts.GetById(
                    transaction.SourceAccountId.Value);

                EnsureActive(source);

                if (source.Balance < transaction.Amount)
                {
                    throw new InsufficientFundsException(
                        source.Id,
                        source.Balance,
                        transaction.Amount);
                }
            }

            if (transaction.DestinationAccountId.HasValue)
            {
                destination = _accounts.GetById(
                    transaction.DestinationAccountId.Value);

                EnsureActive(destination);

                // Detect decimal overflow before debiting the source.
                _ = checked(
                    destination.Balance + transaction.Amount);
            }

            // Retry only the safe pre-execution operation.

            _retryService.Execute(
                () =>
                {
                    _failureSimulator.BeforeExecution();

                    return true;
                },
                transaction.RegisterAttempt);

            switch (transaction.Type)
            {
                case TransactionType.Deposit:

                    destination!.Credit(transaction.Amount);

                    destinationCredited = true;

                    break;

                case TransactionType.Withdrawal:

                    source!.Debit(transaction.Amount);

                    sourceDebited = true;

                    break;

                case TransactionType.Transfer:

                    source!.Debit(transaction.Amount);

                    sourceDebited = true;

                    // Intentionally simulate a failure between
                    // the debit and credit operations.
                    _failureSimulator.AfterDebit();

                    destination!.Credit(transaction.Amount);

                    destinationCredited = true;

                    break;

                default:

                    throw new ArgumentOutOfRangeException(
                        nameof(transaction.Type));
            }

            transaction.MarkCompleted();

            logger.Information(
                "Transaction completed. " +
                "Attempts: {Attempts}, " +
                "SourceBalance: {SourceBalance}, " +
                "DestinationBalance: {DestinationBalance}",
                transaction.Attempts,
                source?.Balance,
                destination?.Balance);

            return CreateResult(
                transaction,
                "Transaction completed successfully.");
        }
        catch (Exception exception)
            when (!registered ||
              transaction.Status != TransactionStatus.Completed)
        {
            string errorCode = GetErrorCode(exception);

            // Rejected duplicate or invalid requests must not
            // modify the previously stored transaction.
            if (!registered)
            {
                logger.Warning(
                    exception,
                    "Transaction request rejected. ErrorCode: {ErrorCode}",
                    errorCode);

                return new TransactionResult(
                    transaction.Id,
                    transaction.Reference,
                    TransactionStatus.Failed,
                    transaction.Amount,
                    transaction.Attempts,
                    exception.Message,
                    errorCode);
            }

            if (sourceDebited || destinationCredited)
            {
                logger.Warning(
                    exception,
                    "Execution failed after balance modification. " +
                    "Starting rollback.");

                try
                {
                    // Reverse operations in reverse order.

                    if (destinationCredited)
                    {
                        destination!.Debit(transaction.Amount);
                    }

                    if (sourceDebited)
                    {
                        source!.Credit(transaction.Amount);
                    }

                    transaction.MarkRolledBack(
                        exception.Message);

                    logger.Warning(
                        "Rollback completed. " +
                        "SourceBalance: {SourceBalance}, " +
                        "DestinationBalance: {DestinationBalance}",
                        source?.Balance,
                        destination?.Balance);
                }
                catch (Exception rollbackException)
                {
                    transaction.MarkFailed(
                        $"Rollback failed: {rollbackException.Message}");

                    logger.Fatal(
                        rollbackException,
                        "CRITICAL: Rollback failed. " +
                        "Manual reconciliation is required.");

                    throw new AggregateException(
                        "Transaction execution and rollback failed.",
                        exception,
                        rollbackException);
                }
            }
            else
            {
                transaction.MarkFailed(exception.Message);
            }

            if (exception is TransactionException &&
                exception is not TransientServiceException)
            {
                logger.Warning(
                    exception,
                    "Transaction rejected. ErrorCode: {ErrorCode}",
                    errorCode);
            }
            else
            {
                logger.Error(
                    exception,
                    "Transaction failed. ErrorCode: {ErrorCode}",
                    errorCode);
            }

            return CreateResult(
                transaction,
                exception.Message,
                errorCode);
        }
        finally
        {
            // Failure configuration applies to one request only.
            _failureSimulator.Reset();

            logger.Information(
                "Transaction processing finished. " +
                "Status: {Status}, Attempts: {Attempts}",
                transaction.Status,
                transaction.Attempts);
        }
    }

    private static void EnsureActive(Account account)
    {
        if (!account.IsActive)
        {
            throw new InvalidOperationException(
                $"Account '{account.AccountNumber}' is inactive.");
        }
    }

    private static string GetErrorCode(Exception exception)
    {
        return exception switch
        {
            TransactionException transactionException =>
                transactionException.ErrorCode,

            OverflowException =>
                "BALANCE_OVERFLOW",

            InvalidOperationException =>
                "INVALID_OPERATION",

            ArgumentException =>
                "INVALID_ARGUMENT",

            _ => "UNEXPECTED_ERROR"
        };
    }

    private static TransactionResult CreateResult(
        Transaction transaction,
        string message,
        string? errorCode = null)
    {
        return new TransactionResult(
            transaction.Id,
            transaction.Reference,
            transaction.Status,
            transaction.Amount,
            transaction.Attempts,
            message,
            errorCode);
    }
}