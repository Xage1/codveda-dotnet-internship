using TransactionProcessor.Enums;

namespace TransactionProcessor.Exceptions;

public sealed class InvalidTransactionStateException
    : TransactionException
{
    public TransactionStatus CurrentStatus { get; }

    public TransactionStatus RequestedStatus { get; }

    public InvalidTransactionStateException(
        TransactionStatus currentStatus,
        TransactionStatus requestedStatus)
        : base(
            $"Cannot transition transaction from " +
            $"{currentStatus} to {requestedStatus}.",
            "INVALID_TRANSACTION_STATE")
    {
        CurrentStatus = currentStatus;
        RequestedStatus = requestedStatus;
    }
}