using TransactionProcessor.Enums;
using TransactionProcessor.Exceptions;
using TransactionProcessor.Interfaces;
using TransactionProcessor.Models;

namespace TransactionProcessor.Repositories;

internal sealed class InMemoryTransactionRepository
    : ITransactionRepository
{
    private readonly Dictionary<Guid, Transaction> _transactions =
        new();

    private readonly Dictionary<string, Guid> _references =
        new(StringComparer.OrdinalIgnoreCase);

    public Transaction Add(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (_transactions.ContainsKey(transaction.Id) ||
            ReferenceExists(transaction.Reference))
        {
            throw new DuplicateTransactionException(
                transaction.Reference);
        }

        _transactions.Add(
            transaction.Id,
            transaction);

        _references.Add(
            transaction.Reference,
            transaction.Id);

        return transaction;
    }

    public Transaction GetById(Guid id)
    {
        if (!_transactions.TryGetValue(
            id,
            out Transaction? transaction))
        {
            throw new KeyNotFoundException(
                $"Transaction '{id}' was not found.");
        }

        return transaction;
    }

    public Transaction? FindByReference(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        if (_references.TryGetValue(
            reference.Trim(),
            out Guid transactionId))
        {
            return GetById(transactionId);
        }

        return null;
    }

    public IReadOnlyList<Transaction> GetAll()
    {
        return _transactions.Values
            .OrderByDescending(transaction =>
                transaction.CreatedAt)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<Transaction> GetByAccount(
        Guid accountId)
    {
        return _transactions.Values
            .Where(transaction =>
                transaction.SourceAccountId == accountId ||
                transaction.DestinationAccountId == accountId)
            .OrderByDescending(transaction =>
                transaction.CreatedAt)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<Transaction> GetByStatus(
        TransactionStatus status)
    {
        return _transactions.Values
            .Where(transaction =>
                transaction.Status == status)
            .OrderByDescending(transaction =>
                transaction.CreatedAt)
            .ToList()
            .AsReadOnly();
    }

    public bool ReferenceExists(string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        return _references.ContainsKey(reference.Trim());
    }
}