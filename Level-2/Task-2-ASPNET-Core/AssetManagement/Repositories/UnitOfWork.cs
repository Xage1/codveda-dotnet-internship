using System.Data;
using AssetManagement.Data;
using AssetManagement.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssetManagement.Repositories;

public sealed class UnitOfWork(
    ApplicationDbContext context,
    IAssetRepository assets,
    ICategoryRepository categories,
    IDepartmentRepository departments,
    IEmployeeRepository employees,
    IAssetAllocationRepository allocations,
    IMaintenanceRepository maintenance) : IUnitOfWork
{
    public IAssetRepository Assets { get; } = assets;

    public ICategoryRepository Categories { get; } = categories;

    public IDepartmentRepository Departments { get; } = departments;

    public IEmployeeRepository Employees { get; } = employees;

    public IAssetAllocationRepository Allocations { get; } = allocations;

    public IMaintenanceRepository Maintenance { get; } = maintenance;

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
        => context.Database.BeginTransactionAsync(
            isolationLevel, cancellationToken);
}
