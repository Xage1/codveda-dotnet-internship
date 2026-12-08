using AssetManagement.Models;

namespace AssetManagement.Interfaces;

public interface IDepartmentRepository : IRepository<Department>
{
    Task<IReadOnlyList<Department>> GetActiveAsync(
        CancellationToken cancellationToken = default);

    Task<Department?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<int> GetEmployeeCountAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);
}
