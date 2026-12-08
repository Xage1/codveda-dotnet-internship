using AssetManagement.Interfaces;
using AssetManagement.Repositories;

namespace AssetManagement.Extensions;

public static class RepositoryServiceExtensions
{
    public static IServiceCollection AddRepositories(
        this IServiceCollection services)
    {
        services.AddScoped(
            typeof(IRepository<>), typeof(Repository<>));

        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();

        services.AddScoped<
            IAssetAllocationRepository, AssetAllocationRepository>();

        services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
