using TransactionProcessor.Models;

namespace TransactionProcessor.Interfaces;

public interface ITransactionService
{
    TransactionResult Process(Transaction transaction);
}