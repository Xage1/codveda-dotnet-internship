using AssetManagement.Data;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Repositories;

public sealed class EmployeeRepository(ApplicationDbContext context)
    : Repository<Employee>(context), IEmployeeRepository
{
    public Task<Employee?> GetByNumberAsync(
        string employeeNumber,
        CancellationToken cancellationToken = default)
    {
        var number = employeeNumber.Trim();

        return Query.Include(x => x.Department)
            .SingleOrDefaultAsync(
                x => x.EmployeeNumber == number, cancellationToken);
    }

    public Task<Employee?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim();

        return Query.Include(x => x.Department)
            .SingleOrDefaultAsync(
                x => x.Email == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetByDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
        => await Query.Include(x => x.Department)
            .Where(x => x.DepartmentId == departmentId)
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetActiveAsync(
        CancellationToken cancellationToken = default)
        => await Query.Include(x => x.Department)
            .Where(x => x.IsActive)
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
}
