using System.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssetManagement.Interfaces;

public interface IUnitOfWork
{
    IAssetRepository Assets { get; }
    ICategoryRepository Categories { get; }
    IDepartmentRepository Departments { get; }
    IEmployeeRepository Employees { get; }
    IAssetAllocationRepository Allocations { get; }
    IMaintenanceRepository Maintenance { get; }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default);
}
