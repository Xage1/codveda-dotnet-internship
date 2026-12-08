namespace AssetManagement.Exceptions;

public sealed class ConcurrencyConflictException : BusinessException
{
    public ConcurrencyConflictException(
        Exception? innerException = null)
        : base(
            "The operation conflicts with another transaction. " +
            "Refresh the affected records and try again.",
            "CONCURRENCY_CONFLICT",
            innerException)
    {
    }
}
