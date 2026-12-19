using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class AssetAllocationRepository(
    ApplicationDbContext context)
    : Repository<AssetAllocation>(context),
      IAssetAllocationRepository
{
    private IQueryable<AssetAllocation> DetailedQuery =>
        Query.Include(x => x.Asset)
            .Include(x => x.Employee)
                .ThenInclude(x => x.Department);

    public Task<AssetAllocation?> GetActiveByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default)
        => DetailedQuery.SingleOrDefaultAsync(
            x => x.AssetId == assetId && x.ReturnedAt == null,
            cancellationToken);

    public async Task<IReadOnlyList<AssetAllocation>> GetByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default)
        => await DetailedQuery.Where(x => x.AssetId == assetId)
            .OrderByDescending(x => x.AllocatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetAllocation>> GetByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
        => await DetailedQuery.Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.AllocatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetAllocation>> GetOverdueAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException(
                "A UTC timestamp is required.", nameof(utcNow));

        return await DetailedQuery
            .Where(x => x.ReturnedAt == null &&
                x.ExpectedReturnAt.HasValue &&
                x.ExpectedReturnAt.Value < utcNow)
            .OrderBy(x => x.ExpectedReturnAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
