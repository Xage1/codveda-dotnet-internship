using AssetManagement.Models;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IAssetRepository : IRepository<Asset>
{
    Task<Asset?> GetByTagAsync(
        string assetTag,
        CancellationToken cancellationToken = default);

    Task<Asset?> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Asset>> SearchAsync(
        AssetQueryParameters parameters,
        CancellationToken cancellationToken = default);
}
