using TransactionProcessor.Enums;
using TransactionProcessor.Models;

namespace TransactionProcessor.Interfaces;

public interface ITransactionRepository
{
    Transaction Add(Transaction transaction);

    Transaction GetById(Guid id);

    Transaction? FindByReference(string reference);

    IReadOnlyList<Transaction> GetAll();

    IReadOnlyList<Transaction> GetByAccount(Guid accountId);

    IReadOnlyList<Transaction> GetByStatus(
        TransactionStatus status);

    bool ReferenceExists(string reference);
}