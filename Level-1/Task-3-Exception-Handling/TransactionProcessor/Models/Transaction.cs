using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Utilities;

namespace TransactionProcessor.Models;

public sealed class Transaction
{
    public Guid Id { get; }

    public string Reference { get; }

    public TransactionType Type { get; }

    public TransactionStatus Status { get; private set; }

    public Guid? SourceAccountId { get; }

    public Guid? DestinationAccountId { get; }

    public decimal Amount { get; }

    public string Currency { get; } = "KES";

    public string Description { get; }

    public string? FailureReason { get; private set; }

    public int Attempts { get; private set; }

    public DateTime CreatedAt { get; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public Transaction(
        string reference,
        TransactionType type,
        decimal amount,
        Guid? sourceAccountId = null,
        Guid? destinationAccountId = null,
        string description = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            reference);

        AmountValidator.ValidatePositive(amount);

        ValidateAccounts(
            type,
            sourceAccountId,
            destinationAccountId);

        Id = Guid.NewGuid();

        Reference = reference.Trim().ToUpperInvariant();

        Type = type;
        Amount = amount;

        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;

        Description = description?.Trim() ?? string.Empty;

        Status = TransactionStatus.Pending;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void MarkProcessing()
    {
        EnsureStatus(TransactionStatus.Pending,
            TransactionStatus.Processing);

        Status = TransactionStatus.Processing;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RegisterAttempt()
    {
        EnsureStatus(TransactionStatus.Processing,
            TransactionStatus.Processing);

        Attempts = checked(Attempts + 1);

        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkCompleted()
    {
        EnsureStatus(TransactionStatus.Processing,
            TransactionStatus.Completed);

        Status = TransactionStatus.Completed;
        FailureReason = null;

        CompletedAt = DateTime.UtcNow;
        UpdatedAt = CompletedAt.Value;
    }

    public void MarkFailed(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        EnsureStatus(TransactionStatus.Processing,
            TransactionStatus.Failed);

        Status = TransactionStatus.Failed;
        FailureReason = reason.Trim();

        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkRolledBack(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        EnsureStatus(TransactionStatus.Processing,
            TransactionStatus.RolledBack);

        Status = TransactionStatus.RolledBack;
        FailureReason = reason.Trim();

        UpdatedAt = DateTime.UtcNow;
    }

    private void EnsureStatus(
        TransactionStatus expected,
        TransactionStatus requested)
    {
        if (Status != expected)
        {
            throw new InvalidTransactionStateException(
                Status,
                requested);
        }
    }

    private static void ValidateAccounts(
        TransactionType type,
        Guid? source,
        Guid? destination)
    {
        if (source == Guid.Empty ||
            destination == Guid.Empty)
        {
            throw new ArgumentException(
                "Account identifiers cannot be empty.");
        }

        switch (type)
        {
            case TransactionType.Deposit:

                if (source.HasValue ||
                    !destination.HasValue)
                {
                    throw new ArgumentException(
                        "Deposit requires only a destination account.");
                }

                break;

            case TransactionType.Withdrawal:

                if (!source.HasValue ||
                    destination.HasValue)
                {
                    throw new ArgumentException(
                        "Withdrawal requires only a source account.");
                }

                break;

            case TransactionType.Transfer:

                if (!source.HasValue ||
                    !destination.HasValue)
                {
                    throw new ArgumentException(
                        "Transfer requires source and destination accounts.");
                }

                if (source == destination)
                {
                    throw new ArgumentException(
                        "Cannot transfer funds to the same account.");
                }

                break;

            default:

                throw new ArgumentOutOfRangeException(
                    nameof(type),
                    "Unsupported transaction type.");
        }
    }

    public override string ToString()
    {
        return
            $"{Reference} | {Type} | " +
            $"{Currency} {Amount:N2} | {Status} | " +
            $"Attempts: {Attempts}";
    }
}