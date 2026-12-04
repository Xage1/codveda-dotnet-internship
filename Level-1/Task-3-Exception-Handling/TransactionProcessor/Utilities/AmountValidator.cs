using TransactionProcessor.Exceptions;

namespace TransactionProcessor.Utilities;

internal static class AmountValidator
{
    public static void ValidatePositive(decimal amount)
    {
        if (amount <= 0 ||
            decimal.Round(amount, 2) != amount)
        {
            throw new InvalidAmountException(amount);
        }
    }

    public static void ValidateOpeningBalance(decimal amount)
    {
        if (amount < 0 ||
            decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Opening balance must be non-negative " +
                "and have no more than two decimal places.");
        }
    }
}