using System.Data;
using AssetManagement.Data;
using AssetManagement.Enums;
using AssetManagement.Interfaces;
using AssetManagement.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Services;

public sealed class DashboardService(
    ApplicationDbContext context,
    TimeProvider clock)
    : IDashboardService
{
    public async Task<DashboardResponse> GetSummaryAsync(
        CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var warrantyLimit = today.AddDays(30);

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead, ct);

        var assets = context.Assets.AsNoTracking();
        var allocations = context.AssetAllocations.AsNoTracking();
        var maintenance = context.MaintenanceRecords.AsNoTracking();
        var employees = context.Employees.AsNoTracking();

        var statusCounts = await assets
            .GroupBy(x => x.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(ct);

        var statuses = Enum.GetValues<AssetStatus>()
            .Select(status => new AssetStatusSummary(
                status,
                statusCounts.FirstOrDefault(
                    x => x.Status == status)?.Count ?? 0))
            .ToArray();

        var values = await assets
            .GroupBy(x => x.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                Count = g.Count(),
                Purchase = g.Sum(x => x.PurchaseCost),
                Current = g.Sum(x => x.CurrentValue)
            })
            .ToListAsync(ct);

        var maintenanceCosts = await maintenance
            .Where(x => x.Status == MaintenanceStatus.Completed)
            .GroupBy(x => x.Asset.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                Cost = g.Sum(x => x.Cost)
            })
            .ToListAsync(ct);

        var financials = values
            .OrderBy(x => x.Currency)
            .Select(x => new CurrencySummary(
                x.Currency,
                x.Count,
                x.Purchase,
                x.Current,
                maintenanceCosts.FirstOrDefault(
                    m => m.Currency == x.Currency)?.Cost ?? 0))
            .ToArray();

        var categories = await context.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CategorySummary(
                x.Id,
                x.Name,
                x.Assets.Count))
            .ToListAsync(ct);

        var departments = await context.Departments
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new DepartmentSummary(
                x.Id,
                x.Name,
                x.Employees.Count,
                x.Employees.SelectMany(e => e.Allocations)
                    .Count(a => a.ReturnedAt == null)))
            .ToListAsync(ct);

        var response = new DashboardResponse(
            GeneratedAt: now,
            TotalAssets: statuses.Sum(x => x.Count),
            TotalCategories: categories.Count,
            TotalDepartments: departments.Count,
            TotalEmployees: await employees.CountAsync(ct),
            ActiveEmployees: await employees.CountAsync(
                x => x.IsActive, ct),
            ActiveAllocations: await allocations.CountAsync(
                x => x.ReturnedAt == null, ct),
            ReturnedAllocations: await allocations.CountAsync(
                x => x.ReturnedAt != null, ct),
            OverdueAllocations: await allocations.CountAsync(
                x => x.ReturnedAt == null &&
                     x.ExpectedReturnAt.HasValue &&
                     x.ExpectedReturnAt.Value < now, ct),
            ScheduledMaintenance: await maintenance.CountAsync(
                x => x.Status == MaintenanceStatus.Scheduled, ct),
            InProgressMaintenance: await maintenance.CountAsync(
                x => x.Status == MaintenanceStatus.InProgress, ct),
            CompletedMaintenance: await maintenance.CountAsync(
                x => x.Status == MaintenanceStatus.Completed, ct),
            CancelledMaintenance: await maintenance.CountAsync(
                x => x.Status == MaintenanceStatus.Cancelled, ct),
            ExpiringWarranties: await assets.CountAsync(
                x => x.WarrantyExpiryDate.HasValue &&
                     x.WarrantyExpiryDate.Value >= today &&
                     x.WarrantyExpiryDate.Value <= warrantyLimit &&
                     x.Status != AssetStatus.Retired &&
                     x.Status != AssetStatus.Lost, ct),
            Financials: financials,
            AssetStatuses: statuses,
            Categories: categories,
            Departments: departments);

        await transaction.CommitAsync(ct);

        return response;
    }
}
