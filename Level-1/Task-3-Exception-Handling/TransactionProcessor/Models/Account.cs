using TransactionProcessor.Exceptions;
using TransactionProcessor.Utilities;

namespace TransactionProcessor.Models;

public sealed class Account
{
    public Guid Id { get; }

    public string AccountNumber { get; }

    public string AccountHolder { get; }

    public decimal Balance { get; private set; }

    public string Currency { get; } = "KES";

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; }

    public DateTime UpdatedAt { get; private set; }

    public Account(
        string accountNumber,
        string accountHolder,
        decimal openingBalance = 0m)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            accountNumber);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            accountHolder);

        AmountValidator.ValidateOpeningBalance(
            openingBalance);

        Id = Guid.NewGuid();

        AccountNumber = accountNumber.Trim();
        AccountHolder = accountHolder.Trim();

        Balance = openingBalance;
        IsActive = true;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Credit(decimal amount)
    {
        EnsureActive();

        AmountValidator.ValidatePositive(amount);

        Balance += amount;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Debit(decimal amount)
    {
        EnsureActive();

        AmountValidator.ValidatePositive(amount);

        if (amount > Balance)
        {
            throw new InsufficientFundsException(
                Id,
                Balance,
                amount);
        }

        Balance -= amount;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException(
                $"Account '{AccountNumber}' is inactive.");
        }
    }

    public override string ToString()
    {
        return
            $"{AccountNumber} | {AccountHolder} | " +
            $"{Currency} {Balance:N2} | " +
            $"{(IsActive ? "Active" : "Inactive")}";
    }
}