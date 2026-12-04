namespace TransactionProcessor.Exceptions;

public sealed class DuplicateTransactionException : TransactionException
{
    public string Reference { get; }

    public DuplicateTransactionException(string reference)
        : base(
            $"Transaction reference '{reference}' already exists.",
            "DUPLICATE_TRANSACTION")
    {
        Reference = reference;
    }
}