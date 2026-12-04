using Serilog;
using TransactionProcessor.Exceptions;

namespace TransactionProcessor.Services;

internal sealed class RetryService
{
    private readonly ILogger _logger;
    private readonly int _maxAttempts;
    private readonly TimeSpan _initialDelay;

    public RetryService(
        ILogger logger,
        int maxAttempts = 3,
        TimeSpan? initialDelay = null)
    {
        ArgumentNullException.ThrowIfNull(logger);

        if (maxAttempts < 1 || maxAttempts > 10)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxAttempts));
        }

        _initialDelay = initialDelay ??
            TimeSpan.FromMilliseconds(200);

        if (_initialDelay < TimeSpan.Zero ||
            _initialDelay > TimeSpan.FromSeconds(5))
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialDelay));
        }

        _logger = logger.ForContext<RetryService>();
        _maxAttempts = maxAttempts;
    }

    public T Execute<T>(
        Func<T> operation,
        Action? onAttempt = null)
    {
        ArgumentNullException.ThrowIfNull(operation);

        for (int attempt = 1;
             attempt <= _maxAttempts;
             attempt++)
        {
            try
            {
                onAttempt?.Invoke();

                _logger.Debug(
                    "Executing attempt {Attempt} of {MaxAttempts}",
                    attempt,
                    _maxAttempts);

                return operation();
            }
            catch (TransientServiceException exception)
                when (attempt < _maxAttempts)
            {
                double delayMilliseconds =
                    _initialDelay.TotalMilliseconds *
                    Math.Pow(2, attempt - 1);

                var delay = TimeSpan.FromMilliseconds(
                    Math.Min(delayMilliseconds, 5000));

                _logger.Warning(
                    exception,
                    "Transient failure on attempt {Attempt}. " +
                    "Retrying after {DelayMilliseconds} ms.",
                    attempt,
                    delay.TotalMilliseconds);

                Thread.Sleep(delay);
            }
            catch (TransientServiceException exception)
            {
                _logger.Error(
                    exception,
                    "Retry limit reached after {Attempts} attempts.",
                    attempt);

                throw;
            }
        }

        throw new InvalidOperationException(
            "Retry execution ended unexpectedly.");
    }
}