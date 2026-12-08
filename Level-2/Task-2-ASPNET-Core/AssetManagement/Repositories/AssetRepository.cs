using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class AssetRepository(ApplicationDbContext context)
    : Repository<Asset>(context), IAssetRepository
{
    public Task<Asset?> GetByTagAsync(
        string assetTag,
        CancellationToken cancellationToken = default)
    {
        var tag = assetTag.Trim();

        return Query.Include(x => x.Category)
            .SingleOrDefaultAsync(
                x => x.AssetTag == tag, cancellationToken);
    }

    public Task<Asset?> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => Query
            .Include(x => x.Category)
            .Include(x => x.Allocations)
                .ThenInclude(x => x.Employee)
            .Include(x => x.MaintenanceRecords)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.Id == id, cancellationToken);

    public async Task<PagedResult<Asset>> SearchAsync(
        AssetQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Asset> query = Query.Include(x => x.Category);

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var pattern = SearchPattern(parameters.Search);

            query = query.Where(x =>
                EF.Functions.ILike(x.Name, pattern, "\\") ||
                EF.Functions.ILike(x.AssetTag, pattern, "\\") ||
                (x.SerialNumber != null &&
                    EF.Functions.ILike(x.SerialNumber, pattern, "\\")) ||
                (x.Manufacturer != null &&
                    EF.Functions.ILike(x.Manufacturer, pattern, "\\")));
        }

        if (parameters.CategoryId.HasValue)
            query = query.Where(x =>
                x.CategoryId == parameters.CategoryId.Value);

        if (parameters.Status.HasValue)
            query = query.Where(x =>
                x.Status == parameters.Status.Value);

        if (parameters.Condition.HasValue)
            query = query.Where(x =>
                x.Condition == parameters.Condition.Value);

        if (!string.IsNullOrWhiteSpace(parameters.Location))
        {
            var pattern = SearchPattern(parameters.Location);

            query = query.Where(x => x.Location != null &&
                EF.Functions.ILike(x.Location, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(parameters.Currency))
        {
            var currency = parameters.Currency.Trim().ToUpperInvariant();
            query = query.Where(x => x.Currency == currency);
        }

        if (parameters.MinimumValue.HasValue)
            query = query.Where(x =>
                x.CurrentValue >= parameters.MinimumValue.Value);

        if (parameters.MaximumValue.HasValue)
            query = query.Where(x =>
                x.CurrentValue <= parameters.MaximumValue.Value);

        var total = await query.CountAsync(cancellationToken);

        var sortBy = parameters.SortBy?.Trim().ToLowerInvariant();

        IOrderedQueryable<Asset> ordered =
            (sortBy, parameters.Descending) switch
            {
                ("assettag", true) =>
                    query.OrderByDescending(x => x.AssetTag),

                ("assettag", false) =>
                    query.OrderBy(x => x.AssetTag),

                ("currentvalue", true) =>
                    query.OrderByDescending(x => x.CurrentValue),

                ("currentvalue", false) =>
                    query.OrderBy(x => x.CurrentValue),

                ("purchasecost", true) =>
                    query.OrderByDescending(x => x.PurchaseCost),

                ("purchasecost", false) =>
                    query.OrderBy(x => x.PurchaseCost),

                ("createdat", true) =>
                    query.OrderByDescending(x => x.CreatedAt),

                ("createdat", false) =>
                    query.OrderBy(x => x.CreatedAt),

                ("status", true) =>
                    query.OrderByDescending(x => x.Status),

                ("status", false) =>
                    query.OrderBy(x => x.Status),

                (_, true) => query.OrderByDescending(x => x.Name),

                _ => query.OrderBy(x => x.Name)
            };

        var items = await ordered
            .ThenBy(x => x.Id)
            .Skip(parameters.Skip)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Asset>(
            items,
            total,
            parameters.PageNumber,
            parameters.PageSize);
    }
}
