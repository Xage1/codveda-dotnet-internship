namespace AssetManagement.Exceptions;

public abstract class BusinessException : Exception
{
    protected BusinessException(
        string message,
        string code,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
