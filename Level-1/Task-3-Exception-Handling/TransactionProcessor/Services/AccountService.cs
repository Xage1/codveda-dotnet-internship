using Serilog;
using TransactionProcessor.Interfaces;
using TransactionProcessor.Models;

namespace TransactionProcessor.Services;

internal sealed class AccountService
{
    private readonly IAccountRepository _repository;
    private readonly ILogger _logger;

    public AccountService(
        IAccountRepository repository,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(logger);

        _repository = repository;
        _logger = logger.ForContext<AccountService>();
    }

    public Account CreateAccount(
        string accountNumber,
        string accountHolder,
        decimal openingBalance = 0m)
    {
        try
        {
            var account = new Account(
                accountNumber,
                accountHolder,
                openingBalance);

            _repository.Add(account);

            _logger.Information(
                "Account created. AccountId: {AccountId}, " +
                "AccountNumber: {AccountNumber}, " +
                "OpeningBalance: {OpeningBalance}",
                account.Id,
                account.AccountNumber,
                account.Balance);

            return account;
        }
        catch (Exception exception)
        {
            _logger.Warning(
                exception,
                "Account creation failed.");

            throw;
        }
    }

    public Account GetAccount(Guid id)
    {
        return _repository.GetById(id);
    }

    public Account? FindByAccountNumber(
        string accountNumber)
    {
        return _repository.FindByAccountNumber(
            accountNumber);
    }

    public IReadOnlyList<Account> GetAllAccounts()
    {
        return _repository.GetAll();
    }

    public void ActivateAccount(Guid id)
    {
        var account = _repository.GetById(id);

        account.Activate();

        _logger.Information(
            "Account activated. AccountId: {AccountId}",
            id);
    }

    public void DeactivateAccount(Guid id)
    {
        var account = _repository.GetById(id);

        account.Deactivate();

        _logger.Information(
            "Account deactivated. AccountId: {AccountId}",
            id);
    }
}