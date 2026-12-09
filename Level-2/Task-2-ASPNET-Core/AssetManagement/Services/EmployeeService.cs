using System.Net.Mail;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Utilities;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class EmployeeService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions)
    : IEmployeeService
{
    public async Task<EmployeeResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var employee = BusinessGuard.Found(
            await unitOfWork.Employees.GetByIdAsync(
                id, cancellationToken),
            nameof(Employee),
            id);

        return employee.ToResponse();
    }

    public async Task<PagedResult<EmployeeResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await unitOfWork.Employees.GetPagedAsync(
            parameters, cancellationToken);

        return BusinessMappings.MapPage(
            page, employee => employee.ToResponse());
    }

    public async Task<IReadOnlyList<EmployeeResponse>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var employees = await unitOfWork.Employees.GetActiveAsync(
            cancellationToken);

        return employees.Select(x => x.ToResponse()).ToArray();
    }

    public async Task<IReadOnlyList<EmployeeResponse>> GetByDepartmentAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(
            departmentId, nameof(departmentId));

        BusinessGuard.Found(
            await unitOfWork.Departments.GetByIdAsync(
                departmentId, cancellationToken),
            nameof(Department),
            departmentId);

        var employees =
            await unitOfWork.Employees.GetByDepartmentAsync(
                departmentId, cancellationToken);

        return employees.Select(x => x.ToResponse()).ToArray();
    }

    public async Task<EmployeeResponse> CreateAsync(
        EmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var values = Validate(request);

        var employee = await transactions.ExecuteAsync(
            async ct =>
            {
                await EnsureDepartmentAsync(
                    values.DepartmentId, true, ct);

                await EnsureUniqueAsync(
                    values.EmployeeNumber,
                    values.Email,
                    null,
                    ct);

                var entity = new Employee
                {
                    EmployeeNumber = values.EmployeeNumber,
                    FirstName = values.FirstName,
                    LastName = values.LastName,
                    Email = values.Email,
                    PhoneNumber = values.PhoneNumber,
                    JobTitle = values.JobTitle,
                    DepartmentId = values.DepartmentId,
                    IsActive = true
                };

                await unitOfWork.Employees.AddAsync(
                    entity, ct);

                return entity;
            },
            cancellationToken);

        return employee.ToResponse();
    }

    public async Task<EmployeeResponse> UpdateAsync(
        Guid id,
        EmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        var values = Validate(request);

        var employee = await transactions.ExecuteAsync(
            async ct =>
            {
                var entity = await GetTrackedAsync(id, ct);

                BusinessGuard.RequireState(
                    entity.IsActive ||
                    entity.DepartmentId == values.DepartmentId,
                    "Inactive employees cannot be transferred.");

                await EnsureDepartmentAsync(
                    values.DepartmentId,
                    entity.IsActive ||
                    entity.DepartmentId != values.DepartmentId,
                    ct);

                await EnsureUniqueAsync(
                    values.EmployeeNumber,
                    values.Email,
                    id,
                    ct);

                entity.EmployeeNumber = values.EmployeeNumber;
                entity.FirstName = values.FirstName;
                entity.LastName = values.LastName;
                entity.Email = values.Email;
                entity.PhoneNumber = values.PhoneNumber;
                entity.JobTitle = values.JobTitle;
                entity.DepartmentId = values.DepartmentId;

                return entity;
            },
            cancellationToken);

        return employee.ToResponse();
    }

    public async Task<EmployeeResponse> TransferAsync(
        Guid id,
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        BusinessGuard.RequiredId(
            departmentId, nameof(departmentId));

        var employee = await transactions.ExecuteAsync(
            async ct =>
            {
                var entity = await GetTrackedAsync(id, ct);

                BusinessGuard.RequireState(
                    entity.IsActive,
                    "Inactive employees cannot be transferred.");

                await EnsureDepartmentAsync(
                    departmentId, true, ct);

                entity.DepartmentId = departmentId;

                return entity;
            },
            cancellationToken);

        return employee.ToResponse();
    }

    public async Task<EmployeeResponse> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        var employee = await transactions.ExecuteAsync(
            async ct =>
            {
                var entity = await GetTrackedAsync(id, ct);

                if (entity.IsActive == isActive)
                    return entity;

                if (isActive)
                {
                    await EnsureDepartmentAsync(
                        entity.DepartmentId, true, ct);
                }
                else
                {
                    var hasActiveAllocations =
                        await unitOfWork.Allocations.ExistsAsync(
                            x => x.EmployeeId == id &&
                                 x.ReturnedAt == null,
                            ct);

                    BusinessGuard.RequireState(
                        !hasActiveAllocations,
                        "Return all allocated assets before " +
                        "deactivating this employee.");
                }

                entity.IsActive = isActive;

                return entity;
            },
            cancellationToken);

        return employee.ToResponse();
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        await transactions.ExecuteAsync(
            async ct =>
            {
                var employee = await GetTrackedAsync(id, ct);

                var hasAllocationHistory =
                    await unitOfWork.Allocations.ExistsAsync(
                        x => x.EmployeeId == id, ct);

                BusinessGuard.RequireState(
                    !hasAllocationHistory,
                    "Employees with allocation history cannot " +
                    "be permanently deleted.");

                BusinessGuard.RequireState(
                    !employee.IsActive,
                    "Deactivate the employee before deletion.");

                unitOfWork.Employees.Remove(employee);

                return true;
            },
            cancellationToken);
    }

    private async Task<Employee> GetTrackedAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return BusinessGuard.Found(
            await unitOfWork.Employees.GetTrackedByIdAsync(
                id, cancellationToken),
            nameof(Employee),
            id);
    }

    private async Task EnsureDepartmentAsync(
        Guid departmentId,
        bool requireActive,
        CancellationToken cancellationToken)
    {
        var department = BusinessGuard.Found(
            await unitOfWork.Departments.GetByIdAsync(
                departmentId, cancellationToken),
            nameof(Department),
            departmentId);

        BusinessGuard.RequireState(
            !requireActive || department.IsActive,
            "The selected department is inactive.");
    }

    private async Task EnsureUniqueAsync(
        string employeeNumber,
        string email,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var normalizedNumber =
            employeeNumber.ToUpperInvariant();

        var normalizedEmail =
            email.ToLowerInvariant();

        var numberExists =
            await unitOfWork.Employees.ExistsAsync(
                x => x.EmployeeNumber.ToUpper() ==
                     normalizedNumber &&
                     (!excludedId.HasValue ||
                      x.Id != excludedId.Value),
                cancellationToken);

        BusinessGuard.RequireState(
            !numberExists,
            "An employee with this number already exists.");

        var emailExists =
            await unitOfWork.Employees.ExistsAsync(
                x => x.Email.ToLower() == normalizedEmail &&
                     (!excludedId.HasValue ||
                      x.Id != excludedId.Value),
                cancellationToken);

        BusinessGuard.RequireState(
            !emailExists,
            "An employee with this email already exists.");
    }

    private static EmployeeRequest Validate(
        EmployeeRequest request)
    {
        BusinessGuard.RequiredId(
            request.DepartmentId,
            nameof(request.DepartmentId));

        var email = BusinessGuard.RequiredText(
            request.Email,
            nameof(request.Email),
            254).ToLowerInvariant();

        BusinessGuard.RequireState(
            MailAddress.TryCreate(email, out var parsed) &&
            string.Equals(
                parsed.Address,
                email,
                StringComparison.OrdinalIgnoreCase),
            "A valid email address is required.");

        return new EmployeeRequest(
            BusinessGuard.RequiredText(
                request.EmployeeNumber,
                nameof(request.EmployeeNumber),
                30).ToUpperInvariant(),

            BusinessGuard.RequiredText(
                request.FirstName,
                nameof(request.FirstName),
                100),

            BusinessGuard.RequiredText(
                request.LastName,
                nameof(request.LastName),
                100),

            email,

            request.DepartmentId,

            BusinessGuard.OptionalText(
                request.PhoneNumber,
                nameof(request.PhoneNumber),
                30),

            BusinessGuard.OptionalText(
                request.JobTitle,
                nameof(request.JobTitle),
                150));
    }
}
