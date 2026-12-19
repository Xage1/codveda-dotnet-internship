using AssetManagement.Models;

namespace AssetManagement.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByNumberAsync(
        string employeeNumber,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetByDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetActiveAsync(
        CancellationToken cancellationToken = default);
}
