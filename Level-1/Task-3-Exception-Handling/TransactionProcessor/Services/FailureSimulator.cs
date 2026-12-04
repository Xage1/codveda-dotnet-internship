using TransactionProcessor.Exceptions;

namespace TransactionProcessor.Services;

internal sealed class FailureSimulator
{
    private int _remainingTransientFailures;

    private bool _failAfterDebit;

    public int RemainingTransientFailures =>
        _remainingTransientFailures;

    public void ConfigureTransientFailures(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        _remainingTransientFailures = count;
    }

    public void ConfigureFailureAfterDebit(
        bool enabled = true)
    {
        _failAfterDebit = enabled;
    }

    public void BeforeExecution()
    {
        if (_remainingTransientFailures == 0)
        {
            return;
        }

        _remainingTransientFailures--;

        throw new TransientServiceException(
            "Simulated temporary service failure. " +
            $"Remaining failures: {_remainingTransientFailures}.");
    }

    public void AfterDebit()
    {
        if (!_failAfterDebit)
        {
            return;
        }

        _failAfterDebit = false;

        throw new InvalidOperationException(
            "Simulated failure after source account debit.");
    }

    public void Reset()
    {
        _remainingTransientFailures = 0;
        _failAfterDebit = false;
    }
}