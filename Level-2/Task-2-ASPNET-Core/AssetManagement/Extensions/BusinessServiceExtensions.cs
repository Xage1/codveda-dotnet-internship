using AssetManagement.Interfaces;
using AssetManagement.Services;

namespace AssetManagement.Extensions;

public static class BusinessServiceExtensions
{
    public static IServiceCollection AddBusinessServices(
        this IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(TimeProvider.System);

        services.AddScoped<
            ITransactionExecutor,
            TransactionExecutor>();

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IDepartmentService, DepartmentService>();

        services.AddScoped<IEmployeeService, EmployeeService>();

        return services;
    }
}
