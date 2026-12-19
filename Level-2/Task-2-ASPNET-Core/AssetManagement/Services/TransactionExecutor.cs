using System.Data;
using AssetManagement.Data;
using AssetManagement.Exceptions;
using AssetManagement.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssetManagement.Services;

public sealed class TransactionExecutor(
    ApplicationDbContext context,
    IUnitOfWork unitOfWork,
    ILogger<TransactionExecutor> logger)
    : ITransactionExecutor
{
    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        cancellationToken.ThrowIfCancellationRequested();

        if (context.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Nested business transactions are not supported.");
        }

        if (context.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "A business transaction requires a clean unit of work.");
        }

        // Discard previously tracked snapshots so that transactional
        // reads do not reuse stale entities.
        context.ChangeTracker.Clear();

        await using var transaction =
            await unitOfWork.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var result = await operation(cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            logger.LogDebug(
                "Business transaction committed successfully.");

            return result;
        }
        catch (Exception exception)
        {
            try
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(
                    rollbackException,
                    "Business transaction rollback failed.");
            }
            finally
            {
                context.ChangeTracker.Clear();
            }

            if (exception is OperationCanceledException)
                throw;

            if (exception is BusinessException)
                throw;

            if (exception is DbUpdateConcurrencyException)
            {
                logger.LogWarning(
                    "Optimistic concurrency conflict detected.");

                throw new ConcurrencyConflictException(exception);
            }

            var postgresException = FindPostgresException(exception);

            if (postgresException is not null)
            {
                logger.LogWarning(
                    "PostgreSQL rejected business transaction. " +
                    "SQL state: {SqlState}; Constraint: {Constraint}",
                    postgresException.SqlState,
                    postgresException.ConstraintName);

                switch (postgresException.SqlState)
                {
                    case PostgresErrorCodes.SerializationFailure:
                    case PostgresErrorCodes.DeadlockDetected:
                        throw new ConcurrencyConflictException(exception);

                    case PostgresErrorCodes.UniqueViolation:
                        throw new BusinessConflictException(
                            "A record with the same unique value " +
                            "already exists.",
                            exception);

                    case PostgresErrorCodes.ForeignKeyViolation:
                        throw new BusinessConflictException(
                            "The operation conflicts with a related record.",
                            exception);

                    case PostgresErrorCodes.CheckViolation:
                        throw new BusinessValidationException(
                            "DatabaseConstraint",
                            "The operation violates a data integrity rule.");
                }
            }

            logger.LogError(
                exception,
                "Unexpected business transaction failure.");

            throw;
        }
    }

    private static PostgresException? FindPostgresException(
        Exception exception)
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is PostgresException postgresException)
                return postgresException;

            current = current.InnerException;
        }

        return null;
    }
}
