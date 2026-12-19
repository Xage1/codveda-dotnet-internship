using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using AssetManagement.Validation;

namespace AssetManagement.Services;

public sealed class AllocationService(
    IUnitOfWork unitOfWork,
    ITransactionExecutor transactions,
    TimeProvider clock)
    : IAllocationService
{
    public async Task<AllocationResponse> GetByIdAsync(
        Guid id, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));

        return Map(BusinessGuard.Found(
            await unitOfWork.Allocations.GetByIdAsync(id, ct),
            nameof(AssetAllocation), id));
    }

    public async Task<PagedResult<AllocationResponse>> GetPagedAsync(
        PaginationParameters parameters,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var page = await unitOfWork.Allocations.GetPagedAsync(
            parameters, ct);

        return new PagedResult<AllocationResponse>(
            page.Items.Select(Map).ToArray(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }

    public async Task<AllocationResponse> AllocateAsync(
        AllocationRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BusinessGuard.RequiredId(
            request.AssetId, nameof(request.AssetId));

        BusinessGuard.RequiredId(
            request.EmployeeId, nameof(request.EmployeeId));

        var notes = BusinessGuard.OptionalText(
            request.Notes, nameof(request.Notes), 2000);

        var expectedReturn =
            request.ExpectedReturnAt?.UtcDateTime;

        var allocation = await transactions.ExecuteAsync(
            async token =>
            {
                var now = clock.GetUtcNow().UtcDateTime;

                BusinessGuard.Require(
                    !expectedReturn.HasValue ||
                    expectedReturn.Value >= now,
                    nameof(request.ExpectedReturnAt),
                    "Expected return cannot precede allocation.");

                var asset = BusinessGuard.Found(
                    await unitOfWork.Assets.GetTrackedByIdAsync(
                        request.AssetId, token),
                    nameof(Asset), request.AssetId);

                var employee = BusinessGuard.Found(
                    await unitOfWork.Employees.GetByIdAsync(
                        request.EmployeeId, token),
                    nameof(Employee), request.EmployeeId);

                var department = BusinessGuard.Found(
                    await unitOfWork.Departments.GetByIdAsync(
                        employee.DepartmentId, token),
                    nameof(Department), employee.DepartmentId);

                var category = BusinessGuard.Found(
                    await unitOfWork.Categories.GetByIdAsync(
                        asset.CategoryId, token),
                    nameof(Category), asset.CategoryId);

                BusinessGuard.RequireState(
                    employee.IsActive && department.IsActive,
                    "Employee and department must be active.");

                BusinessGuard.RequireState(
                    category.IsActive,
                    "The asset category is inactive.");

                BusinessGuard.RequireState(
                    asset.Status == AssetStatus.Available,
                    "Only available assets can be allocated.");

                BusinessGuard.RequireState(
                    asset.Condition != AssetCondition.Damaged &&
                    asset.Condition != AssetCondition.Poor,
                    "Poor or damaged assets require inspection.");

                var alreadyAllocated =
                    await unitOfWork.Allocations.ExistsAsync(
                        x => x.AssetId == asset.Id &&
                             x.ReturnedAt == null,
                        token);

                BusinessGuard.RequireState(
                    !alreadyAllocated,
                    "This asset already has an active allocation.");

                var maintenancePending =
                    await unitOfWork.Maintenance.ExistsAsync(
                        x => x.AssetId == asset.Id &&
                            (x.Status == MaintenanceStatus.Scheduled ||
                             x.Status == MaintenanceStatus.InProgress),
                        token);

                BusinessGuard.RequireState(
                    !maintenancePending,
                    "Resolve pending maintenance before allocation.");

                var entity = new AssetAllocation
                {
                    AssetId = asset.Id,
                    EmployeeId = employee.Id,
                    AllocatedAt = now,
                    ExpectedReturnAt = expectedReturn,
                    ConditionAtAllocation = asset.Condition,
                    AllocationNotes = notes
                };

                asset.Status = AssetStatus.Allocated;

                await unitOfWork.Allocations.AddAsync(
                    entity, token);

                return entity;
            }, ct);

        return Map(allocation);
    }

    public async Task<AllocationResponse> ReturnAsync(
        Guid id,
        ReturnAssetRequest request,
        CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(id, nameof(id));
        ArgumentNullException.ThrowIfNull(request);

        BusinessGuard.Require(
            Enum.IsDefined(request.Condition),
            nameof(request.Condition),
            "Invalid return condition.");

        var notes = BusinessGuard.OptionalText(
            request.Notes, nameof(request.Notes), 2000);

        var allocation = await transactions.ExecuteAsync(
            async token =>
            {
                var entity = BusinessGuard.Found(
                    await unitOfWork.Allocations.GetTrackedByIdAsync(
                        id, token),
                    nameof(AssetAllocation), id);

                BusinessGuard.RequireState(
                    entity.ReturnedAt is null,
                    "This allocation has already been returned.");

                var asset = BusinessGuard.Found(
                    await unitOfWork.Assets.GetTrackedByIdAsync(
                        entity.AssetId, token),
                    nameof(Asset), entity.AssetId);

                BusinessGuard.RequireState(
                    asset.Status == AssetStatus.Allocated,
                    "Asset status conflicts with its allocation.");

                var now = clock.GetUtcNow().UtcDateTime;

                BusinessGuard.RequireState(
                    now >= entity.AllocatedAt,
                    "Return date cannot precede allocation.");

                entity.ReturnedAt = now;
                entity.ConditionAtReturn = request.Condition;
                entity.ReturnNotes = notes;

                asset.Condition = request.Condition;
                asset.Status = AssetStatus.Available;

                return entity;
            }, ct);

        return Map(allocation);
    }

    public async Task<IReadOnlyList<AllocationResponse>>
        GetByAssetAsync(
            Guid assetId, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(assetId, nameof(assetId));

        BusinessGuard.Found(
            await unitOfWork.Assets.GetByIdAsync(assetId, ct),
            nameof(Asset), assetId);

        var records =
            await unitOfWork.Allocations.GetByAssetAsync(
                assetId, ct);

        return records.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<AllocationResponse>>
        GetByEmployeeAsync(
            Guid employeeId, CancellationToken ct = default)
    {
        BusinessGuard.RequiredId(employeeId, nameof(employeeId));

        BusinessGuard.Found(
            await unitOfWork.Employees.GetByIdAsync(employeeId, ct),
            nameof(Employee), employeeId);

        var records =
            await unitOfWork.Allocations.GetByEmployeeAsync(
                employeeId, ct);

        return records.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<AllocationResponse>>
        GetOverdueAsync(CancellationToken ct = default)
    {
        var records =
            await unitOfWork.Allocations.GetOverdueAsync(
                clock.GetUtcNow().UtcDateTime, ct);

        return records.Select(Map).ToArray();
    }

    private static AllocationResponse Map(AssetAllocation entity)
        => new(
            entity.Id,
            entity.AssetId,
            entity.EmployeeId,
            entity.AllocatedAt,
            entity.ExpectedReturnAt,
            entity.ReturnedAt,
            entity.ConditionAtAllocation,
            entity.ConditionAtReturn,
            entity.AllocationNotes,
            entity.ReturnNotes);
}
