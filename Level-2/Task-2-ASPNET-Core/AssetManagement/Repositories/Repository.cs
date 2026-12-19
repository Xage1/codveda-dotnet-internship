using System.Linq.Expressions;
using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public class Repository<T>(ApplicationDbContext context)
    : IRepository<T> where T : BaseEntity
{
    protected ApplicationDbContext Context { get; } = context;

    protected DbSet<T> Set => Context.Set<T>();

    protected IQueryable<T> Query => Set.AsNoTracking();

    public Task<T?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => Query.SingleOrDefaultAsync(
            x => x.Id == id, cancellationToken);

    public async Task<T?> GetTrackedByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => await Set.FindAsync(
            new object?[] { id }, cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => await Query.OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        => await Query.Where(predicate)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<T>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var total = await Query.CountAsync(cancellationToken);

        var items = await Query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(parameters.Skip)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(
            items,
            total,
            parameters.PageNumber,
            parameters.PageSize);
    }

    public Task<bool> ExistsAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        => Query.AnyAsync(predicate, cancellationToken);

    public Task<int> CountAsync(
        CancellationToken cancellationToken = default)
        => Query.CountAsync(cancellationToken);

    public async Task AddAsync(
        T entity,
        CancellationToken cancellationToken = default)
    {
        await Set.AddAsync(entity, cancellationToken);
    }

    public void Update(T entity)
    {
        if (Context.Entry(entity).State == EntityState.Detached)
        {
            Set.Update(entity);
        }
    }

    public void Remove(T entity) => Set.Remove(entity);

    protected static string SearchPattern(string value)
    {
        var escaped = value.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return $"%{escaped}%";
    }
}
