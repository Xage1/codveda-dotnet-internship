using AssetManagement.Models;

namespace AssetManagement.Interfaces;

public interface IAssetAllocationRepository
    : IRepository<AssetAllocation>
{
    Task<AssetAllocation?> GetActiveByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetAllocation>> GetByAssetAsync(
        Guid assetId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetAllocation>> GetByEmployeeAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetAllocation>> GetOverdueAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}
