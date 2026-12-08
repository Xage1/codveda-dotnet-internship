using AssetManagement.Data;
using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class MaintenanceRepository(
    ApplicationDbContext context)
    : Repository<MaintenanceRecord>(context),
      IMaintenanceRepository
{
    public async Task<IReadOnlyList<MaintenanceRecord>> GetByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default)
        => await Query.Include(x => x.Asset)
            .Where(x => x.AssetId == assetId)
            .OrderByDescending(x => x.ScheduledAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MaintenanceRecord>> GetScheduledAsync(
        CancellationToken cancellationToken = default)
        => await Query.Include(x => x.Asset)
            .Where(x => x.Status == MaintenanceStatus.Scheduled)
            .OrderBy(x => x.ScheduledAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MaintenanceRecord>> GetInProgressAsync(
        CancellationToken cancellationToken = default)
        => await Query.Include(x => x.Asset)
            .Where(x => x.Status == MaintenanceStatus.InProgress)
            .OrderBy(x => x.StartedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<decimal> GetTotalCompletedCostAsync(
        Guid assetId,
        CancellationToken cancellationToken = default)
        => await Query.Where(x =>
                x.AssetId == assetId &&
                x.Status == MaintenanceStatus.Completed)
            .SumAsync(x => (decimal?)x.Cost, cancellationToken)
            ?? 0m;
}
