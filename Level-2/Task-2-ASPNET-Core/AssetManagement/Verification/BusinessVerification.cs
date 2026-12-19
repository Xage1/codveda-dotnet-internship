using AssetManagement.Data;
using AssetManagement.Enums;
using AssetManagement.Exceptions;
using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Verification;

public static class BusinessVerification
{
    public static async Task<int> RunAsync(
        IServiceProvider services,
        CancellationToken ct = default)
    {
        var passed = 0;
        var failed = 0;

        void Check(bool condition, string name)
        {
            if (!condition)
            {
                failed++;
                Console.WriteLine($"[FAIL] {name}");
                return;
            }

            passed++;
            Console.WriteLine($"[PASS] {name}");
        }

        async Task Reject<TException>(
            Func<Task> operation,
            string name)
            where TException : Exception
        {
            try
            {
                await operation();
                Check(false, name);
            }
            catch (TException)
            {
                Check(true, name);
            }
        }

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine(" EAMS BUSINESS INTEGRATION VERIFICATION");
        Console.WriteLine("========================================");

        await using var scope = services.CreateAsyncScope();

        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();

        // Refuse to execute against the development database.
        if (db.Database.GetDbConnection().Database
            != "asset_management_test")
        {
            Console.WriteLine(
                "[FAIL] Business verification requires asset_management_test.");

            return 1;
        }

        if (!await db.Database.CanConnectAsync(ct))
        {
            Console.WriteLine("[FAIL] Test database unavailable.");
            return 1;
        }

        // Require an empty, dedicated verification database.
        if (await db.Categories.AnyAsync(ct) ||
            await db.Departments.AnyAsync(ct) ||
            await db.Employees.AnyAsync(ct) ||
            await db.Assets.AnyAsync(ct) ||
            await db.AssetAllocations.AnyAsync(ct) ||
            await db.MaintenanceRecords.AnyAsync(ct))
        {
            Console.WriteLine(
                "[FAIL] Verification database must be empty.");

            return 1;
        }

        try
        {
            Console.WriteLine();
            Console.WriteLine("--- Dependency injection ---");

            var categories =
                provider.GetRequiredService<ICategoryService>();

            var departments =
                provider.GetRequiredService<IDepartmentService>();

            var employees =
                provider.GetRequiredService<IEmployeeService>();

            var assets =
                provider.GetRequiredService<IAssetService>();

            var allocations =
                provider.GetRequiredService<IAllocationService>();

            var maintenance =
                provider.GetRequiredService<IMaintenanceService>();

            var dashboard =
                provider.GetRequiredService<IDashboardService>();

            var transactions =
                provider.GetRequiredService<ITransactionExecutor>();

            Check(categories is not null, "Category service resolves");
            Check(departments is not null, "Department service resolves");
            Check(employees is not null, "Employee service resolves");
            Check(assets is not null, "Asset service resolves");
            Check(allocations is not null, "Allocation service resolves");
            Check(maintenance is not null, "Maintenance service resolves");
            Check(dashboard is not null, "Dashboard service resolves");
            Check(transactions is not null, "Transaction executor resolves");

            Console.WriteLine();
            Console.WriteLine("--- Category management ---");

            var category = await categories!.CreateAsync(
                new CategoryRequest(
                    "Verification Equipment",
                    "Integration test category"), ct);

            Check(category.Id != Guid.Empty, "Category created");
            Check(category.IsActive, "New category is active");

            Check(
                (await categories.GetByIdAsync(category.Id, ct)).Name
                    == category.Name,
                "Category retrieval");

            await Reject<BusinessConflictException>(
                () => categories.CreateAsync(
                    new CategoryRequest("verification equipment"), ct),
                "Duplicate category rejected");

            await Reject<BusinessValidationException>(
                () => categories.CreateAsync(
                    new CategoryRequest(" "), ct),
                "Blank category name rejected");

            category = await categories.UpdateAsync(
                category.Id,
                new CategoryRequest(
                    "Engineering Equipment",
                    "Updated category"), ct);

            Check(
                category.Name == "Engineering Equipment",
                "Category updated");

            Console.WriteLine();
            Console.WriteLine("--- Department management ---");

            var department = await departments!.CreateAsync(
                new DepartmentRequest(
                    "Engineering",
                    "eng",
                    Location: "Nairobi"), ct);

            Check(department.Id != Guid.Empty, "Department created");
            Check(department.IsActive, "Department is active");
            Check(department.Code == "ENG", "Department code normalized");

            await Reject<BusinessConflictException>(
                () => departments.CreateAsync(
                    new DepartmentRequest(
                        "Duplicate Engineering", "ENG"), ct),
                "Duplicate department code rejected");

            await Reject<BusinessConflictException>(
                () => departments.CreateAsync(
                    new DepartmentRequest(
                        "engineering", "ENG2"), ct),
                "Duplicate department name rejected");

            var operations = await departments.CreateAsync(
                new DepartmentRequest(
                    "Operations", "OPS"), ct);

            Check(
                operations.Id != department.Id,
                "Second department created");

            Console.WriteLine();
            Console.WriteLine("--- Employee management ---");

            var employeeRequest = new EmployeeRequest(
                "emp-001",
                "Test",
                "Engineer",
                "ENGINEER@example.com",
                department.Id);

            var employee = await employees!.CreateAsync(
                employeeRequest, ct);

            Check(employee.Id != Guid.Empty, "Employee created");
            Check(employee.IsActive, "Employee is active");
            Check(
                employee.EmployeeNumber == "EMP-001",
                "Employee number normalized");

            Check(
                employee.Email == "engineer@example.com",
                "Employee email normalized");

            Check(
                employee.DepartmentId == department.Id,
                "Employee department assigned");

            await Reject<BusinessConflictException>(
                () => employees.CreateAsync(
                    employeeRequest with
                    {
                        Email = "another@example.com"
                    }, ct),
                "Duplicate employee number rejected");

            await Reject<BusinessConflictException>(
                () => employees.CreateAsync(
                    employeeRequest with
                    {
                        EmployeeNumber = "EMP-002"
                    }, ct),
                "Duplicate employee email rejected");

            await Reject<EntityNotFoundException>(
                () => employees.CreateAsync(
                    employeeRequest with
                    {
                        EmployeeNumber = "EMP-003",
                        Email = "missing@example.com",
                        DepartmentId = Guid.NewGuid()
                    }, ct),
                "Unknown department rejected");

            await Reject<BusinessConflictException>(
                () => departments.SetActiveAsync(
                    department.Id, false, ct),
                "Department with active employees cannot deactivate");

            await employees.SetActiveAsync(
                employee.Id, false, ct);

            Check(
                !(await employees.GetByIdAsync(employee.Id, ct)).IsActive,
                "Employee deactivated");

            await Reject<BusinessConflictException>(
                () => employees.UpdateAsync(
                    employee.Id,
                    employeeRequest with
                    {
                        DepartmentId = operations.Id
                    }, ct),
                "Inactive employee transfer bypass rejected");

            await employees.SetActiveAsync(
                employee.Id, true, ct);

            Check(
                (await employees.GetByIdAsync(employee.Id, ct)).IsActive,
                "Employee reactivated");

            employee = await employees.UpdateAsync(
                employee.Id,
                employeeRequest with
                {
                    DepartmentId = operations.Id
                }, ct);

            Check(
                employee.DepartmentId == operations.Id,
                "Active employee department updated");

            Console.WriteLine();
            Console.WriteLine("--- Asset management and valuation ---");

            var assetRequest = new AssetRequest(
                "test-asset-001",
                "Verification Laptop",
                category.Id,
                100000m,
                80000m,
                Condition: AssetCondition.Good);

            var asset = await assets!.CreateAsync(
                assetRequest, ct);

            Check(asset.Id != Guid.Empty, "Asset created");
            Check(
                asset.Status == AssetStatus.Available,
                "New asset is available");

            Check(
                asset.AssetTag == "TEST-ASSET-001",
                "Asset tag normalized");

            Check(
                asset.DepreciationAmount == 20000m,
                "Depreciation amount calculated");

            Check(
                asset.DepreciationPercentage == 20m,
                "Depreciation percentage calculated");

            await Reject<BusinessConflictException>(
                () => assets.CreateAsync(assetRequest, ct),
                "Duplicate asset tag rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-001",
                        PurchaseCost = -100m
                    }, ct),
                "Negative purchase cost rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-002",
                        CurrentValue = 120000m
                    }, ct),
                "Excessive current value rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-003",
                        Currency = "INVALID"
                    }, ct),
                "Invalid currency format rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-004",
                        Condition = (AssetCondition)999
                    }, ct),
                "Invalid condition rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-005",
                        CurrentValue = 10.123m
                    }, ct),
                "Excess decimal precision rejected");

            await Reject<BusinessValidationException>(
                () => assets.CreateAsync(
                    assetRequest with
                    {
                        AssetTag = "INVALID-006",
                        PurchaseDate = new DateOnly(2026, 1, 1),
                        WarrantyExpiryDate = new DateOnly(2025, 1, 1)
                    }, ct),
                "Invalid warranty dates rejected");

            asset = await assets.UpdateValuationAsync(
                asset.Id,
                new AssetValuationRequest(75000m), ct);

            Check(
                asset.CurrentValue == 75000m,
                "Asset valuation updated");

            Check(
                asset.DepreciationPercentage == 25m,
                "Depreciation recalculated");

            var search = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Search = "verification",
                    PageSize = 10
                }, ct);

            Check(
                search.Items.Any(x => x.Id == asset.Id),
                "Business asset search");

            await Reject<BusinessConflictException>(
                () => categories.SetActiveAsync(
                    category.Id, false, ct),
                "Category with active assets cannot deactivate");

            Console.WriteLine();
            Console.WriteLine("--- Allocation and returns ---");

            var allocationRequest = new AllocationRequest(
                asset.Id,
                employee.Id,
                DateTimeOffset.UtcNow.AddDays(7),
                "Assigned for verification");

            var allocation = await allocations!.AllocateAsync(
                allocationRequest, ct);

            Check(allocation.IsActive, "Allocation created");
            Check(
                allocation.EmployeeId == employee.Id,
                "Allocation employee recorded");

            Check(
                allocation.ConditionAtAllocation == AssetCondition.Good,
                "Initial condition recorded");

            Check(
                (await assets.GetByIdAsync(asset.Id, ct)).Status
                    == AssetStatus.Allocated,
                "Asset status changed atomically");

            await Reject<BusinessConflictException>(
                () => allocations.AllocateAsync(allocationRequest, ct),
                "Duplicate allocation rejected");

            await Reject<BusinessConflictException>(
                () => assets.RetireAsync(asset.Id, ct),
                "Allocated asset cannot retire");

            await Reject<BusinessConflictException>(
                () => assets.MarkLostAsync(asset.Id, ct),
                "Allocated asset cannot be marked lost");

            await Reject<BusinessConflictException>(
                () => employees.SetActiveAsync(
                    employee.Id, false, ct),
                "Employee with active allocation cannot deactivate");

            await Reject<BusinessConflictException>(
                () => assets.UpdateAsync(
                    asset.Id, assetRequest, ct),
                "Allocated asset cannot be edited");

            Check(
                (await allocations.GetByEmployeeAsync(
                    employee.Id, ct)).Count == 1,
                "Employee allocation history");

            allocation = await allocations.ReturnAsync(
                allocation.Id,
                new ReturnAssetRequest(
                    AssetCondition.Fair,
                    "Returned after verification"), ct);

            Check(!allocation.IsActive, "Allocation closed");
            Check(allocation.ReturnedAt.HasValue, "Return date recorded");
            Check(
                allocation.ConditionAtReturn == AssetCondition.Fair,
                "Return condition recorded");

            asset = await assets.GetByIdAsync(asset.Id, ct);

            Check(
                asset.Status == AssetStatus.Available,
                "Returned asset available");

            Check(
                asset.Condition == AssetCondition.Fair,
                "Asset condition updated");

            await Reject<BusinessConflictException>(
                () => allocations.ReturnAsync(
                    allocation.Id,
                    new ReturnAssetRequest(AssetCondition.Good), ct),
                "Duplicate return rejected");

            Console.WriteLine();
            Console.WriteLine("--- Maintenance lifecycle ---");

            var maintenanceRequest = new MaintenanceRequest(
                asset.Id,
                "Preventive servicing",
                MaintenanceType.Preventive,
                DateTimeOffset.UtcNow.AddDays(1));

            var record = await maintenance!.ScheduleAsync(
                maintenanceRequest, ct);

            Check(
                record.Status == MaintenanceStatus.Scheduled,
                "Maintenance scheduled");

            await Reject<BusinessConflictException>(
                () => maintenance.ScheduleAsync(
                    maintenanceRequest, ct),
                "Duplicate pending maintenance rejected");

            await Reject<BusinessConflictException>(
                () => allocations.AllocateAsync(
                    allocationRequest, ct),
                "Scheduled maintenance blocks allocation");

            await Reject<BusinessConflictException>(
                () => maintenance.CompleteAsync(
                    record.Id,
                    new CompleteMaintenanceRequest(
                        1000m, AssetCondition.Good), ct),
                "Unstarted maintenance cannot complete");

            record = await maintenance.StartAsync(record.Id, ct);

            Check(
                record.Status == MaintenanceStatus.InProgress,
                "Maintenance started");

            Check(record.StartedAt.HasValue, "Start date recorded");

            Check(
                (await assets.GetByIdAsync(asset.Id, ct)).Status
                    == AssetStatus.UnderMaintenance,
                "Asset placed under maintenance");

            await Reject<BusinessConflictException>(
                () => maintenance.StartAsync(record.Id, ct),
                "Duplicate maintenance start rejected");

            await Reject<BusinessValidationException>(
                () => maintenance.CompleteAsync(
                    record.Id,
                    new CompleteMaintenanceRequest(
                        -100m, AssetCondition.Good), ct),
                "Negative maintenance cost rejected");

            record = await maintenance.CompleteAsync(
                record.Id,
                new CompleteMaintenanceRequest(
                    2500m,
                    AssetCondition.Excellent,
                    "Servicing completed"), ct);

            Check(
                record.Status == MaintenanceStatus.Completed,
                "Maintenance completed");

            Check(record.CompletedAt.HasValue, "Completion date recorded");
            Check(record.Cost == 2500m, "Maintenance cost recorded");

            asset = await assets.GetByIdAsync(asset.Id, ct);

            Check(
                asset.Status == AssetStatus.Available,
                "Serviced asset available");

            Check(
                asset.Condition == AssetCondition.Excellent,
                "Serviced asset condition updated");

            await Reject<BusinessConflictException>(
                () => maintenance.CancelAsync(record.Id, ct),
                "Completed maintenance cannot cancel");

            var cancelled = await maintenance.ScheduleAsync(
                maintenanceRequest with
                {
                    Title = "Cancelled servicing"
                }, ct);

            cancelled = await maintenance.CancelAsync(
                cancelled.Id, ct);

            Check(
                cancelled.Status == MaintenanceStatus.Cancelled,
                "Scheduled maintenance cancelled");

            var aborted = await maintenance.ScheduleAsync(
                maintenanceRequest with
                {
                    Title = "Aborted servicing"
                }, ct);

            await maintenance.StartAsync(aborted.Id, ct);
            await maintenance.CancelAsync(aborted.Id, ct);

            Check(
                (await assets.GetByIdAsync(asset.Id, ct)).Condition
                    == AssetCondition.Poor,
                "Aborted maintenance requires inspection");

            await Reject<BusinessConflictException>(
                () => allocations.AllocateAsync(
                    allocationRequest, ct),
                "Poor-condition asset cannot allocate");

            Console.WriteLine();
            Console.WriteLine("--- Financial and condition integrity ---");

            await Reject<BusinessConflictException>(
                () => assets.UpdateAsync(
                    asset.Id,
                    assetRequest with
                    {
                        Currency = "USD",
                        CurrentValue = 75000m,
                        Condition = AssetCondition.Poor
                    }, ct),
                "Historical maintenance currency protected");

            Check(
                (await assets.GetByIdAsync(asset.Id, ct)).Currency
                    == "KES",
                "Rejected currency change preserves original currency");

            await Reject<BusinessConflictException>(
                () => assets.UpdateAsync(
                    asset.Id,
                    assetRequest with
                    {
                        CurrentValue = 75000m,
                        Condition = AssetCondition.Excellent
                    }, ct),
                "Direct condition improvement bypass rejected");

            Check(
                (await assets.GetByIdAsync(asset.Id, ct)).Condition
                    == AssetCondition.Poor,
                "Rejected condition change preserves inspection requirement");

            Console.WriteLine();
            Console.WriteLine("--- Dashboard analytics ---");

            var usdAsset = await assets.CreateAsync(
                new AssetRequest(
                    "USD-ASSET-001",
                    "Imported equipment",
                    category.Id,
                    1000m,
                    900m,
                    "USD"), ct);

            var summary = await dashboard!.GetSummaryAsync(ct);

            Check(summary.TotalAssets == 2, "Dashboard asset count");
            Check(summary.TotalCategories == 1, "Dashboard category count");
            Check(summary.TotalDepartments == 2, "Dashboard department count");
            Check(summary.TotalEmployees == 1, "Dashboard employee count");
            Check(summary.ActiveEmployees == 1, "Active employee count");
            Check(summary.ActiveAllocations == 0, "Active allocation count");
            Check(summary.ReturnedAllocations == 1, "Returned allocation count");
            Check(summary.CompletedMaintenance == 1, "Completed maintenance count");
            Check(summary.CancelledMaintenance == 2, "Cancelled maintenance count");
            Check(summary.Financials.Count == 2, "Currencies separated");

            var kes = summary.Financials.Single(
                x => x.Currency == "KES");

            var usd = summary.Financials.Single(
                x => x.Currency == "USD");

            Check(kes.PurchaseValue == 100000m, "KES purchase value");
            Check(kes.CurrentValue == 75000m, "KES current value");
            Check(kes.Depreciation == 25000m, "KES depreciation");
            Check(kes.CompletedMaintenanceCost == 2500m, "KES maintenance cost");
            Check(usd.PurchaseValue == 1000m, "USD purchase value");
            Check(usd.CurrentValue == 900m, "USD current value");

            Console.WriteLine();
            Console.WriteLine("--- Concurrent allocation ---");

            var raceAsset = await assets.CreateAsync(
                assetRequest with
                {
                    AssetTag = "CONCURRENT-001",
                    Name = "Concurrent allocation fixture"
                }, ct);

            var gate = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<bool> AttemptAllocation()
            {
                await using var concurrentScope =
                    services.CreateAsyncScope();

                var service = concurrentScope.ServiceProvider
                    .GetRequiredService<IAllocationService>();

                await gate.Task;

                try
                {
                    await service.AllocateAsync(
                        new AllocationRequest(
                            raceAsset.Id, employee.Id), ct);

                    return true;
                }
                catch (BusinessConflictException)
                {
                    return false;
                }
                catch (ConcurrencyConflictException)
                {
                    return false;
                }
            }

            var first = AttemptAllocation();
            var second = AttemptAllocation();

            gate.SetResult(true);

            var outcomes = await Task.WhenAll(first, second);

            Check(
                outcomes.Count(x => x) == 1,
                "Exactly one concurrent allocation succeeds");

            var activeCount = await db.AssetAllocations
                .AsNoTracking()
                .CountAsync(
                    x => x.AssetId == raceAsset.Id &&
                         x.ReturnedAt == null, ct);

            Check(
                activeCount == 1,
                "Database contains one active allocation");

            Check(
                (await assets.GetByIdAsync(raceAsset.Id, ct)).Status
                    == AssetStatus.Allocated,
                "Concurrent allocation preserves asset status");

            var raceHistory = await allocations.GetByAssetAsync(
                raceAsset.Id, ct);

            var activeAllocation = raceHistory.Single(x => x.IsActive);

            await allocations.ReturnAsync(
                activeAllocation.Id,
                new ReturnAssetRequest(AssetCondition.Good), ct);

            Console.WriteLine();
            Console.WriteLine("--- Transaction rollback ---");

            var unitOfWork =
                provider.GetRequiredService<IUnitOfWork>();

            var rollbackId = Guid.NewGuid();

            await Reject<BusinessConflictException>(
                () => transactions!.ExecuteAsync<bool>(
                    async token =>
                    {
                        await unitOfWork.Categories.AddAsync(
                            new AssetManagement.Models.Category
                            {
                                Id = rollbackId,
                                Name = "Rollback fixture"
                            }, token);

                        await unitOfWork.SaveChangesAsync(token);

                        throw new BusinessConflictException(
                            "Intentional rollback");
                    }, ct),
                "Transaction rejects intentional failure");

            Check(
                !await db.Categories.AsNoTracking()
                    .AnyAsync(x => x.Id == rollbackId, ct),
                "Failed transaction rolled back persisted insert");

            Console.WriteLine();
            Console.WriteLine("--- Terminal asset lifecycle ---");

            var retired = await assets.RetireAsync(
                raceAsset.Id, ct);

            Check(
                retired.Status == AssetStatus.Retired,
                "Asset retired");

            Check(retired.CurrentValue == 0m, "Retired asset value zero");

            await Reject<BusinessConflictException>(
                () => assets.UpdateValuationAsync(
                    retired.Id,
                    new AssetValuationRequest(100m), ct),
                "Retired asset cannot revalue");

            var lost = await assets.MarkLostAsync(
                usdAsset.Id, ct);

            Check(lost.Status == AssetStatus.Lost, "Asset marked lost");
            Check(lost.CurrentValue == 900m, "Lost asset retains value");

            await Reject<BusinessConflictException>(
                () => allocations.AllocateAsync(
                    new AllocationRequest(lost.Id, employee.Id), ct),
                "Lost asset cannot allocate");
        }
        catch (Exception exception)
        {
            failed++;
            Console.WriteLine(
                $"[FAIL] Unexpected verification error: {exception}");
        }
        finally
        {
            Console.WriteLine();
            Console.WriteLine("--- Verification fixture cleanup ---");

            try
            {
                db.ChangeTracker.Clear();

                await using var cleanup =
                    await db.Database.BeginTransactionAsync(
                        CancellationToken.None);

                await db.AssetAllocations.ExecuteDeleteAsync();
                await db.MaintenanceRecords.ExecuteDeleteAsync();
                await db.Assets.ExecuteDeleteAsync();
                await db.Employees.ExecuteDeleteAsync();
                await db.Departments.ExecuteDeleteAsync();
                await db.Categories.ExecuteDeleteAsync();

                await cleanup.CommitAsync();

                Check(
                    !await db.Categories.AnyAsync() &&
                    !await db.Departments.AnyAsync() &&
                    !await db.Employees.AnyAsync() &&
                    !await db.Assets.AnyAsync() &&
                    !await db.AssetAllocations.AnyAsync() &&
                    !await db.MaintenanceRecords.AnyAsync(),
                    "Verification database restored to empty state");
            }
            catch (Exception exception)
            {
                failed++;
                Console.WriteLine(
                    $"[FAIL] Fixture cleanup: {exception.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine(" BUSINESS VERIFICATION SUMMARY");
        Console.WriteLine("========================================");
        Console.WriteLine($"Passed: {passed}");
        Console.WriteLine($"Failed: {failed}");
        Console.WriteLine($"Total:  {passed + failed}");
        Console.WriteLine("========================================");

        return failed == 0 ? 0 : 1;
    }
}
