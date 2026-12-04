using TransactionProcessor.Models;

namespace TransactionProcessor.Interfaces;

public interface IAccountRepository
{
    Account Add(Account account);

    Account GetById(Guid id);

    Account? FindByAccountNumber(string accountNumber);

    IReadOnlyList<Account> GetAll();

    bool Exists(Guid id);
}