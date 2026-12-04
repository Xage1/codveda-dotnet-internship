namespace TransactionProcessor.Exceptions;

public abstract class TransactionException : Exception
{
    public string ErrorCode { get; }

    protected TransactionException(
        string message,
        string errorCode,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}