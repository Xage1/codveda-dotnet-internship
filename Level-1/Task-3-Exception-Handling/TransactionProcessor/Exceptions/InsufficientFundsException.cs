namespace TransactionProcessor.Exceptions;

public sealed class InsufficientFundsException : TransactionException
{
    public Guid AccountId { get; }

    public decimal AvailableBalance { get; }

    public decimal RequestedAmount { get; }

    public InsufficientFundsException(
        Guid accountId,
        decimal availableBalance,
        decimal requestedAmount)
        : base(
            $"Insufficient funds. Available: KES {availableBalance:N2}, " +
            $"Requested: KES {requestedAmount:N2}.",
            "INSUFFICIENT_FUNDS")
    {
        AccountId = accountId;
        AvailableBalance = availableBalance;
        RequestedAmount = requestedAmount;
    }
}