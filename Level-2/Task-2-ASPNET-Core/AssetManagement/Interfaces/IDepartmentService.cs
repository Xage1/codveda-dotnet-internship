using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IDepartmentService
{
    Task<DepartmentResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<DepartmentResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<DepartmentResponse> CreateAsync(
        DepartmentRequest request,
        CancellationToken cancellationToken = default);

    Task<DepartmentResponse> UpdateAsync(
        Guid id,
        DepartmentRequest request,
        CancellationToken cancellationToken = default);

    Task<DepartmentResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
