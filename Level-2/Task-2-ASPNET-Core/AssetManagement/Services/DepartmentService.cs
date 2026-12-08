using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Utilities;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class DepartmentService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions)
    : IDepartmentService
{
    public async Task<DepartmentResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var entity = BusinessGuard.Found(
            await unitOfWork.Departments.GetByIdAsync(
                id, cancellationToken),
            nameof(Department),
            id);

        return entity.ToResponse();
    }

    public async Task<PagedResult<DepartmentResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await unitOfWork.Departments.GetPagedAsync(
            parameters, cancellationToken);

        return BusinessMappings.MapPage(
            page, entity => entity.ToResponse());
    }

    public async Task<IReadOnlyList<DepartmentResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var entities = await unitOfWork.Departments.GetActiveAsync(
            cancellationToken);

        return entities.Select(x => x.ToResponse()).ToArray();
    }

    public async Task<DepartmentResponse> CreateAsync(
        DepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var values = Validate(request);

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                await EnsureUniqueAsync(
                    values.Name, values.Code, null, ct);

                var department = new Department
                {
                    Name = values.Name,
                    Code = values.Code,
                    Description = values.Description,
                    Location = values.Location,
                    IsActive = true
                };

                await unitOfWork.Departments.AddAsync(
                    department, ct);

                return department;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task<DepartmentResponse> UpdateAsync(
        Guid id,
        DepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        var values = Validate(request);

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                var department = await GetTrackedAsync(id, ct);

                await EnsureUniqueAsync(
                    values.Name, values.Code, id, ct);

                department.Name = values.Name;
                department.Code = values.Code;
                department.Description = values.Description;
                department.Location = values.Location;

                return department;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task<DepartmentResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var entity = await transactions.ExecuteAsync(
            async ct =>
            {
                var department = await GetTrackedAsync(id, ct);

                if (department.IsActive == isActive)
                    return department;

                if (!isActive)
                {
                    var hasActiveEmployees =
                        await unitOfWork.Employees.ExistsAsync(
                            x => x.DepartmentId == id && x.IsActive,
                            ct);

                    BusinessGuard.RequireState(
                        !hasActiveEmployees,
                        "A department containing active employees " +
                        "cannot be deactivated.");
                }

                department.IsActive = isActive;

                return department;
            },
            cancellationToken);

        return entity.ToResponse();
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        await transactions.ExecuteAsync(
            async ct =>
            {
                var department = await GetTrackedAsync(id, ct);

                var hasEmployees =
                    await unitOfWork.Employees.ExistsAsync(
                        x => x.DepartmentId == id, ct);

                BusinessGuard.RequireState(
                    !hasEmployees,
                    "A department referenced by employees " +
                    "cannot be deleted.");

                unitOfWork.Departments.Remove(department);

                return true;
            },
            cancellationToken);
    }

    private async Task<Department> GetTrackedAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return BusinessGuard.Found(
            await unitOfWork.Departments.GetTrackedByIdAsync(
                id, cancellationToken),
            nameof(Department),
            id);
    }

    private async Task EnsureUniqueAsync(
        string name,
        string code,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.ToLowerInvariant();
        var normalizedCode = code.ToUpperInvariant();

        var nameExists = await unitOfWork.Departments.ExistsAsync(
            x => x.Name.ToLower() == normalizedName &&
                 (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        BusinessGuard.RequireState(
            !nameExists,
            "A department with this name already exists.");

        var codeExists = await unitOfWork.Departments.ExistsAsync(
            x => x.Code.ToUpper() == normalizedCode &&
                 (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        BusinessGuard.RequireState(
            !codeExists,
            "A department with this code already exists.");
    }

    private static DepartmentRequest Validate(
        DepartmentRequest request)
    {
        return new DepartmentRequest(
            BusinessGuard.RequiredText(
                request.Name, nameof(request.Name), 150),

            BusinessGuard.RequiredText(
                request.Code, nameof(request.Code), 30)
                .ToUpperInvariant(),

            BusinessGuard.OptionalText(
                request.Description,
                nameof(request.Description), 1000),

            BusinessGuard.OptionalText(
                request.Location,
                nameof(request.Location), 200));
    }
}
