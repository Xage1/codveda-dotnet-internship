using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IAssetService
{
    Task<AssetResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default);

    Task<PagedResult<AssetResponse>> SearchAsync(
        AssetQueryParameters parameters,
        CancellationToken ct = default);

    Task<AssetResponse> CreateAsync(
        AssetRequest request,
        CancellationToken ct = default);

    Task<AssetResponse> UpdateAsync(
        Guid id, AssetRequest request,
        CancellationToken ct = default);

    Task<AssetResponse> UpdateValuationAsync(
        Guid id, AssetValuationRequest request,
        CancellationToken ct = default);

    Task<AssetResponse> RetireAsync(
        Guid id, CancellationToken ct = default);

    Task<AssetResponse> MarkLostAsync(
        Guid id, CancellationToken ct = default);
}
