namespace TransactionProcessor.Exceptions;

public sealed class InvalidAmountException : TransactionException
{
    public decimal Amount { get; }

    public InvalidAmountException(decimal amount)
        : base(
            $"Invalid transaction amount: KES {amount:N2}. " +
            "Amount must be positive and have no more than two decimal places.",
            "INVALID_AMOUNT")
    {
        Amount = amount;
    }
}