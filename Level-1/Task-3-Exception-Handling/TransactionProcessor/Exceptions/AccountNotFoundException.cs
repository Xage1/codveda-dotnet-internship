namespace TransactionProcessor.Exceptions;

public sealed class AccountNotFoundException : TransactionException
{
    public Guid AccountId { get; }

    public AccountNotFoundException(Guid accountId)
        : base(
            $"Account '{accountId}' was not found.",
            "ACCOUNT_NOT_FOUND")
    {
        AccountId = accountId;
    }
}