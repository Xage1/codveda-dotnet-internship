using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IAllocationService
{
    Task<AllocationResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default);

    Task<PagedResult<AllocationResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken ct = default);

    Task<AllocationResponse> AllocateAsync(
        AllocationRequest request,
        CancellationToken ct = default);

    Task<AllocationResponse> ReturnAsync(
        Guid id,
        ReturnAssetRequest request,
        CancellationToken ct = default);

    Task<IReadOnlyList<AllocationResponse>> GetByAssetAsync(
        Guid assetId, CancellationToken ct = default);

    Task<IReadOnlyList<AllocationResponse>> GetByEmployeeAsync(
        Guid employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<AllocationResponse>> GetOverdueAsync(
        CancellationToken ct = default);
}
