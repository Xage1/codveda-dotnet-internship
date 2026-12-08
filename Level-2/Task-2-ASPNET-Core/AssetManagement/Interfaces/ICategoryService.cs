using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface ICategoryService
{
    Task<CategoryResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CategoryResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<CategoryResponse> CreateAsync(
        CategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<CategoryResponse> UpdateAsync(
        Guid id,
        CategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<CategoryResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
