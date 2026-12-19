using System.Data;
using AssetManagement.Data;
using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models;
using AssetManagement.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Verification;

public static class RepositoryVerification
{
    public static async Task<int> RunAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var passed = 0;
        var failed = 0;

        async Task Check(
            string name,
            Func<Task<bool>> assertion)
        {
            try
            {
                if (await assertion())
                {
                    passed++;
                    Console.WriteLine($"[PASS] {name}");
                }
                else
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name}");
                }
            }
            catch (Exception exception)
            {
                failed++;
                Console.WriteLine(
                    $"[FAIL] {name}: " +
                    $"{exception.GetType().Name}: {exception.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine(" EAMS REPOSITORY VERIFICATION");
        Console.WriteLine("========================================");

        await using var scope = services.CreateAsyncScope();

        var provider = scope.ServiceProvider;

        var context =
            provider.GetRequiredService<ApplicationDbContext>();

        var unit =
            provider.GetRequiredService<IUnitOfWork>();

        var assets = unit.Assets;
        var categories = unit.Categories;
        var departments = unit.Departments;
        var employees = unit.Employees;
        var allocations = unit.Allocations;
        var maintenance = unit.Maintenance;

        var ct = cancellationToken;

        // ========================================
        // DEPENDENCY INJECTION - 8 CHECKS
        // ========================================

        Console.WriteLine("\n--- Dependency injection ---");

        await Check("Asset repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                assets,
                provider.GetRequiredService<IAssetRepository>())));

        await Check("Category repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                categories,
                provider.GetRequiredService<ICategoryRepository>())));

        await Check("Department repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                departments,
                provider.GetRequiredService<IDepartmentRepository>())));

        await Check("Employee repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                employees,
                provider.GetRequiredService<IEmployeeRepository>())));

        await Check("Allocation repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                allocations,
                provider.GetRequiredService<IAssetAllocationRepository>())));

        await Check("Maintenance repository resolves", () =>
            Task.FromResult(ReferenceEquals(
                maintenance,
                provider.GetRequiredService<IMaintenanceRepository>())));

        await Check("Generic repository resolves", () =>
            Task.FromResult(
                provider.GetRequiredService<IRepository<Asset>>()
                is not null));

        await Check("Unit of Work has scoped lifetime", () =>
            Task.FromResult(ReferenceEquals(
                unit,
                provider.GetRequiredService<IUnitOfWork>())));

        // ========================================
        // GENERIC REPOSITORY - 8 CHECKS
        // ========================================

        Console.WriteLine("\n--- Generic repository ---");

        var allAssets = await assets.GetAllAsync(ct);

        if (allAssets.Count == 0)
        {
            Console.WriteLine(
                "[FAIL] Seed data required for verification.");

            return 1;
        }

        var sampleAsset = allAssets.First();

        await Check("Asset count equals 50", async () =>
            await assets.CountAsync(ct) == 50);

        await Check("GetAll returns 50 assets", () =>
            Task.FromResult(allAssets.Count == 50));

        await Check("GetById returns existing asset", async () =>
            (await assets.GetByIdAsync(sampleAsset.Id, ct))?.Id
                == sampleAsset.Id);

        await Check("Unknown ID returns null", async () =>
            await assets.GetByIdAsync(Guid.NewGuid(), ct) is null);

        await Check("Exists detects existing asset", () =>
            assets.ExistsAsync(x => x.Id == sampleAsset.Id, ct));

        await Check("Exists rejects unknown asset", async () =>
            !await assets.ExistsAsync(
                x => x.Id == Guid.Empty, ct));

        await Check("Find returns available assets", async () =>
        {
            var result = await assets.FindAsync(
                x => x.Status == AssetStatus.Available, ct);

            return result.Count == 25 &&
                result.All(x => x.Status == AssetStatus.Available);
        });

        await Check("Generic pagination returns correct metadata",
            async () =>
        {
            var result = await assets.GetPagedAsync(
                new PaginationParameters
                {
                    PageNumber = 1,
                    PageSize = 10
                }, ct);

            return result.Items.Count == 10 &&
                result.TotalCount == 50 &&
                result.TotalPages == 5 &&
                result.HasNextPage &&
                !result.HasPreviousPage;
        });

        // ========================================
        // ASSET REPOSITORY - 15 CHECKS
        // ========================================

        Console.WriteLine("\n--- Asset repository ---");

        await Check("Find asset by tag", async () =>
            (await assets.GetByTagAsync(
                sampleAsset.AssetTag, ct))?.Id == sampleAsset.Id);

        await Check("Asset details include category", async () =>
            (await assets.GetDetailsAsync(
                sampleAsset.Id, ct))?.Category is not null);

        await Check("Case-insensitive asset tag search", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Search = sampleAsset.AssetTag.ToLowerInvariant(),
                    PageSize = 100
                }, ct);

            return result.Items.Any(x => x.Id == sampleAsset.Id);
        });

        await Check("Unknown search returns empty result", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Search = Guid.NewGuid().ToString()
                }, ct);

            return result.TotalCount == 0 &&
                result.Items.Count == 0;
        });

        await Check("Search escapes SQL wildcard characters", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Search = "%",
                    PageSize = 100
                }, ct);

            return result.Items.All(x =>
                x.Name.Contains('%') ||
                x.AssetTag.Contains('%') ||
                x.SerialNumber?.Contains('%') == true ||
                x.Manufacturer?.Contains('%') == true)
                && result.TotalCount == allAssets.Count(x =>
                    x.Name.Contains('%') ||
                    x.AssetTag.Contains('%') ||
                    x.SerialNumber?.Contains('%') == true ||
                    x.Manufacturer?.Contains('%') == true);
        });

        await Check("Filter by category", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    CategoryId = sampleAsset.CategoryId,
                    PageSize = 100
                }, ct);

            return result.TotalCount == allAssets.Count(
                x => x.CategoryId == sampleAsset.CategoryId)
                && result.Items.All(
                    x => x.CategoryId == sampleAsset.CategoryId);
        });

        await Check("Filter by available status", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Status = AssetStatus.Available,
                    PageSize = 100
                }, ct);

            return result.TotalCount == 25 &&
                result.Items.All(
                    x => x.Status == AssetStatus.Available);
        });

        await Check("Filter by allocated status", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Status = AssetStatus.Allocated,
                    PageSize = 100
                }, ct);

            return result.TotalCount == 15 &&
                result.Items.All(
                    x => x.Status == AssetStatus.Allocated);
        });

        await Check("Filter by asset condition", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Condition = sampleAsset.Condition,
                    PageSize = 100
                }, ct);

            return result.TotalCount == allAssets.Count(
                x => x.Condition == sampleAsset.Condition)
                && result.Items.All(
                    x => x.Condition == sampleAsset.Condition);
        });

        await Check("Filter by currency", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    Currency = "kes",
                    PageSize = 100
                }, ct);

            return result.TotalCount == 50 &&
                result.Items.All(x => x.Currency == "KES");
        });

        await Check("Filter by minimum value", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    MinimumValue = 10000m,
                    PageSize = 100
                }, ct);

            return result.TotalCount == allAssets.Count(
                x => x.CurrentValue >= 10000m)
                && result.Items.All(x => x.CurrentValue >= 10000m);
        });

        await Check("Filter by maximum value", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    MaximumValue = 100000m,
                    PageSize = 100
                }, ct);

            return result.TotalCount == allAssets.Count(
                x => x.CurrentValue <= 100000m)
                && result.Items.All(x => x.CurrentValue <= 100000m);
        });

        await Check("Sort current value ascending", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    SortBy = "currentvalue",
                    PageSize = 100
                }, ct);

            var values = result.Items
                .Select(x => x.CurrentValue).ToArray();

            return values.Length == 50 &&
                values.SequenceEqual(values.OrderBy(x => x));
        });

        await Check("Sort current value descending", async () =>
        {
            var result = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    SortBy = "currentvalue",
                    Descending = true,
                    PageSize = 100
                }, ct);

            var values = result.Items
                .Select(x => x.CurrentValue).ToArray();

            return values.Length == 50 &&
                values.SequenceEqual(
                    values.OrderByDescending(x => x));
        });

        await Check("Pagination has no duplicate assets", async () =>
        {
            var first = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    PageNumber = 1,
                    PageSize = 10,
                    SortBy = "name"
                }, ct);

            var second = await assets.SearchAsync(
                new AssetQueryParameters
                {
                    PageNumber = 2,
                    PageSize = 10,
                    SortBy = "name"
                }, ct);

            return first.Items.Count == 10 &&
                second.Items.Count == 10 &&
                first.TotalCount == 50 &&
                second.TotalCount == 50 &&
                !first.Items.Select(x => x.Id)
                    .Intersect(second.Items.Select(x => x.Id))
                    .Any();
        });

        // ========================================
        // CATEGORY REPOSITORY - 4 CHECKS
        // ========================================

        Console.WriteLine("\n--- Category repository ---");

        var allCategories = await categories.GetAllAsync(ct);
        var sampleCategory = allCategories.First();

        await Check("Category count equals 8", async () =>
            await categories.CountAsync(ct) == 8);

        await Check("Find category by name", async () =>
            (await categories.GetByNameAsync(
                sampleCategory.Name, ct))?.Id == sampleCategory.Id);

        await Check("Active categories filter", async () =>
        {
            var result = await categories.GetActiveAsync(ct);

            return result.Count ==
                allCategories.Count(x => x.IsActive)
                && result.All(x => x.IsActive);
        });

        await Check("Category asset count", async () =>
            await categories.GetAssetCountAsync(
                sampleCategory.Id, ct) ==
            allAssets.Count(x => x.CategoryId == sampleCategory.Id));

        // ========================================
        // DEPARTMENT REPOSITORY - 4 CHECKS
        // ========================================

        Console.WriteLine("\n--- Department repository ---");

        var allDepartments = await departments.GetAllAsync(ct);
        var allEmployees = await employees.GetAllAsync(ct);
        var sampleDepartment = allDepartments.First();

        await Check("Department count equals 6", async () =>
            await departments.CountAsync(ct) == 6);

        await Check("Find department by code", async () =>
            (await departments.GetByCodeAsync(
                sampleDepartment.Code, ct))?.Id == sampleDepartment.Id);

        await Check("Active departments filter", async () =>
        {
            var result = await departments.GetActiveAsync(ct);

            return result.Count ==
                allDepartments.Count(x => x.IsActive)
                && result.All(x => x.IsActive);
        });

        await Check("Department employee count", async () =>
            await departments.GetEmployeeCountAsync(
                sampleDepartment.Id, ct) ==
            allEmployees.Count(
                x => x.DepartmentId == sampleDepartment.Id));

        // ========================================
        // EMPLOYEE REPOSITORY - 5 CHECKS
        // ========================================

        Console.WriteLine("\n--- Employee repository ---");

        var sampleEmployee = allEmployees.First();

        await Check("Employee count equals 20", async () =>
            await employees.CountAsync(ct) == 20);

        await Check("Find employee by number", async () =>
            (await employees.GetByNumberAsync(
                sampleEmployee.EmployeeNumber, ct))?.Id
                == sampleEmployee.Id);

        await Check("Find employee by email", async () =>
            (await employees.GetByEmailAsync(
                sampleEmployee.Email, ct))?.Id == sampleEmployee.Id);

        await Check("Filter employees by department", async () =>
        {
            var result = await employees.GetByDepartmentAsync(
                sampleEmployee.DepartmentId, ct);

            return result.Count == allEmployees.Count(
                x => x.DepartmentId == sampleEmployee.DepartmentId)
                && result.All(x =>
                    x.DepartmentId == sampleEmployee.DepartmentId &&
                    x.Department is not null);
        });

        await Check("Active employees filter", async () =>
        {
            var result = await employees.GetActiveAsync(ct);

            return result.Count ==
                allEmployees.Count(x => x.IsActive)
                && result.All(x => x.IsActive);
        });

        // ========================================
        // ALLOCATION REPOSITORY - 5 CHECKS
        // ========================================

        Console.WriteLine("\n--- Allocation repository ---");

        var allAllocations = await allocations.GetAllAsync(ct);

        var activeAllocation = allAllocations.First(
            x => x.ReturnedAt == null);

        await Check("Allocation count equals 25", async () =>
            await allocations.CountAsync(ct) == 25);

        await Check("Find active allocation", async () =>
            (await allocations.GetActiveByAssetAsync(
                activeAllocation.AssetId, ct))?.Id
                == activeAllocation.Id);

        await Check("Asset allocation history", async () =>
        {
            var result = await allocations.GetByAssetAsync(
                activeAllocation.AssetId, ct);

            return result.Count == allAllocations.Count(
                x => x.AssetId == activeAllocation.AssetId)
                && result.All(
                    x => x.AssetId == activeAllocation.AssetId);
        });

        await Check("Employee allocation history", async () =>
        {
            var result = await allocations.GetByEmployeeAsync(
                activeAllocation.EmployeeId, ct);

            return result.Count == allAllocations.Count(
                x => x.EmployeeId == activeAllocation.EmployeeId)
                && result.All(
                    x => x.EmployeeId == activeAllocation.EmployeeId);
        });

        await Check("Overdue allocation detection", async () =>
        {
            var now = DateTime.UtcNow;

            var result = await allocations.GetOverdueAsync(now, ct);

            var expected = allAllocations.Where(x =>
                x.ReturnedAt == null &&
                x.ExpectedReturnAt.HasValue &&
                x.ExpectedReturnAt.Value < now)
                .Select(x => x.Id)
                .OrderBy(x => x);

            return result.Select(x => x.Id)
                .OrderBy(x => x)
                .SequenceEqual(expected);
        });

        // ========================================
        // MAINTENANCE REPOSITORY - 5 CHECKS
        // ========================================

        Console.WriteLine("\n--- Maintenance repository ---");

        var allMaintenance = await maintenance.GetAllAsync(ct);
        var sampleMaintenance = allMaintenance.First();

        await Check("Maintenance count equals 15", async () =>
            await maintenance.CountAsync(ct) == 15);

        await Check("Asset maintenance history", async () =>
        {
            var result = await maintenance.GetByAssetAsync(
                sampleMaintenance.AssetId, ct);

            return result.Count == allMaintenance.Count(
                x => x.AssetId == sampleMaintenance.AssetId)
                && result.All(
                    x => x.AssetId == sampleMaintenance.AssetId);
        });

        await Check("Scheduled maintenance filter", async () =>
        {
            var result = await maintenance.GetScheduledAsync(ct);

            return result.Count == allMaintenance.Count(
                x => x.Status == MaintenanceStatus.Scheduled)
                && result.All(
                    x => x.Status == MaintenanceStatus.Scheduled);
        });

        await Check("In-progress maintenance filter", async () =>
        {
            var result = await maintenance.GetInProgressAsync(ct);

            return result.Count == allMaintenance.Count(
                x => x.Status == MaintenanceStatus.InProgress)
                && result.All(
                    x => x.Status == MaintenanceStatus.InProgress);
        });

        await Check("Completed maintenance cost", async () =>
        {
            var expected = allMaintenance.Where(x =>
                x.AssetId == sampleMaintenance.AssetId &&
                x.Status == MaintenanceStatus.Completed)
                .Sum(x => x.Cost);

            return await maintenance.GetTotalCompletedCostAsync(
                sampleMaintenance.AssetId, ct) == expected;
        });

        // ========================================
        // UNIT OF WORK - 6 CHECKS
        // ========================================

        Console.WriteLine("\n--- Unit of Work and transactions ---");

        var fixture = new Category
        {
            Id = Guid.NewGuid(),
            Name = $"VERIFY-{Guid.NewGuid():N}",
            Description = "Temporary repository verification fixture",
            IsActive = true
        };

        await using (var transaction =
            await unit.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, ct))
        {
            try
            {
                await Check("Repository add and SaveChanges", async () =>
                {
                    await categories.AddAsync(fixture, ct);

                    return await unit.SaveChangesAsync(ct) > 0 &&
                        await categories.ExistsAsync(
                            x => x.Id == fixture.Id, ct);
                });

                await Check("Tracked entity retrieval", async () =>
                {
                    var tracked = await categories
                        .GetTrackedByIdAsync(fixture.Id, ct);

                    return tracked is not null &&
                        context.Entry(tracked).State
                            == EntityState.Unchanged;
                });

                await Check("Tracked entity update", async () =>
                {
                    var tracked = await categories
                        .GetTrackedByIdAsync(fixture.Id, ct);

                    if (tracked is null)
                        return false;

                    tracked.Description = "Updated verification fixture";

                    categories.Update(tracked);

                    await unit.SaveChangesAsync(ct);

                    var result = await categories
                        .GetByIdAsync(fixture.Id, ct);

                    return result?.Description ==
                        "Updated verification fixture";
                });

                await Check("Read-only queries are not tracked", async () =>
                {
                    var result = await categories
                        .GetByIdAsync(fixture.Id, ct);

                    return result is not null &&
                        context.Entry(result).State
                            == EntityState.Detached;
                });

                await Check("Repository remove and SaveChanges", async () =>
                {
                    var tracked = await categories
                        .GetTrackedByIdAsync(fixture.Id, ct);

                    if (tracked is null)
                        return false;

                    categories.Remove(tracked);

                    await unit.SaveChangesAsync(ct);

                    var removed = !await categories.ExistsAsync(
                        x => x.Id == fixture.Id, ct);

                    // Reinsert so rollback is tested against
                    // a record that actually exists.
                    await categories.AddAsync(fixture, ct);
                    await unit.SaveChangesAsync(ct);

                    return removed &&
                        await categories.ExistsAsync(
                            x => x.Id == fixture.Id, ct);
                });
            }
            finally
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);

                context.ChangeTracker.Clear();
            }
        }

        await Check("Rollback removes temporary fixture", async () =>
            !await categories.ExistsAsync(
                x => x.Id == fixture.Id, ct)
            && await categories.CountAsync(ct) == 8);

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine(" VERIFICATION SUMMARY");
        Console.WriteLine("========================================");
        Console.WriteLine($"Passed: {passed}");
        Console.WriteLine($"Failed: {failed}");
        Console.WriteLine($"Total:  {passed + failed}");
        Console.WriteLine("========================================");

        return failed == 0 && passed == 60 ? 0 : 1;
    }
}
