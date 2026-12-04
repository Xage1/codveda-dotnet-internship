using TransactionProcessor.Exceptions;
using TransactionProcessor.Interfaces;
using TransactionProcessor.Models;

namespace TransactionProcessor.Repositories;

internal sealed class InMemoryAccountRepository
    : IAccountRepository
{
    private readonly Dictionary<Guid, Account> _accounts = new();

    private readonly Dictionary<string, Guid> _accountNumbers =
        new(StringComparer.OrdinalIgnoreCase);

    public Account Add(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (_accounts.ContainsKey(account.Id))
        {
            throw new InvalidOperationException(
                $"Account ID '{account.Id}' already exists.");
        }

        if (_accountNumbers.ContainsKey(account.AccountNumber))
        {
            throw new InvalidOperationException(
                $"Account number '{account.AccountNumber}' already exists.");
        }

        _accounts.Add(account.Id, account);

        _accountNumbers.Add(
            account.AccountNumber,
            account.Id);

        return account;
    }

    public Account GetById(Guid id)
    {
        if (!_accounts.TryGetValue(id, out Account? account))
        {
            throw new AccountNotFoundException(id);
        }

        return account;
    }

    public Account? FindByAccountNumber(string accountNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            accountNumber);

        if (_accountNumbers.TryGetValue(
            accountNumber.Trim(),
            out Guid accountId))
        {
            return GetById(accountId);
        }

        return null;
    }

    public IReadOnlyList<Account> GetAll()
    {
        return _accounts.Values
            .OrderBy(account => account.AccountNumber)
            .ToList()
            .AsReadOnly();
    }

    public bool Exists(Guid id)
    {
        return _accounts.ContainsKey(id);
    }
}