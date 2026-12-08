namespace AssetManagement.Exceptions;

public sealed class BusinessConflictException : BusinessException
{
    public BusinessConflictException(
        string message,
        Exception? innerException = null)
        : base(message, "BUSINESS_CONFLICT", innerException)
    {
    }
}
