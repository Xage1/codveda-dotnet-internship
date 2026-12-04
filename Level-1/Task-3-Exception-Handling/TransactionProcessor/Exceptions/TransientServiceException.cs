namespace TransactionProcessor.Exceptions;

public sealed class TransientServiceException : TransactionException
{
    public TransientServiceException(
        string message,
        Exception? innerException = null)
        : base(
            message,
            "TRANSIENT_SERVICE_FAILURE",
            innerException)
    {
    }
}
