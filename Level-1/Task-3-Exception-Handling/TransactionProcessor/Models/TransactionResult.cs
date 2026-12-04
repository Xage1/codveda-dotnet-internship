using TransactionProcessor.Enums;

namespace TransactionProcessor.Models;

public sealed record TransactionResult(
    Guid TransactionId,
    string Reference,
    TransactionStatus Status,
    decimal Amount,
    int Attempts,
    string Message,
    string? ErrorCode = null)
{
    public bool IsSuccess =>
        Status == TransactionStatus.Completed;
}