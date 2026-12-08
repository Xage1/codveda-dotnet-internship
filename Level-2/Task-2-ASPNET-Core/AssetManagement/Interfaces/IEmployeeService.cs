using AssetManagement.Models.DTOs;

namespace AssetManagement.Interfaces;

public interface IEmployeeService
{
    Task<EmployeeResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<EmployeeResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeResponse>> GetByDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse> CreateAsync(
        EmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse> UpdateAsync(
        Guid id,
        EmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse> TransferAsync(
        Guid id,
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
