using AssetManagement.Models;

namespace AssetManagement.Interfaces;

public interface IMaintenanceRepository
    : IRepository<MaintenanceRecord>
{
    Task<IReadOnlyList<MaintenanceRecord>> GetByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaintenanceRecord>> GetScheduledAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaintenanceRecord>> GetInProgressAsync(
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalCompletedCostAsync(
        Guid assetId,
        CancellationToken cancellationToken = default);
}
