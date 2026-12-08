namespace AssetManagement.Exceptions;

public sealed class BusinessValidationException : BusinessException
{
    public BusinessValidationException(
        string field,
        string message)
        : base(message, "VALIDATION_ERROR")
    {
        Errors = new Dictionary<string, string[]>
        {
            [field] = new[] { message }
        };
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
