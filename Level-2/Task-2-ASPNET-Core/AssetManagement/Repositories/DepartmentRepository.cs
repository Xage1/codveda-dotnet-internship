using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class DepartmentRepository(ApplicationDbContext context)
    : Repository<Department>(context), IDepartmentRepository
{
    public async Task<IReadOnlyList<Department>> GetActiveAsync(
        CancellationToken cancellationToken = default)
        => await Query.Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<Department?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim();

        return Query.SingleOrDefaultAsync(
            x => x.Code == normalized, cancellationToken);
    }

    public Task<int> GetEmployeeCountAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
        => Context.Employees.CountAsync(
            x => x.DepartmentId == departmentId, cancellationToken);
}
