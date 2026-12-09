using AssetManagement.Enums;

namespace AssetManagement.Models.DTOs;

public sealed record CurrencySummary(
    string Currency,
    int AssetCount,
    decimal PurchaseValue,
    decimal CurrentValue,
    decimal CompletedMaintenanceCost)
{
    public decimal Depreciation =>
        PurchaseValue - CurrentValue;

    public decimal DepreciationPercentage =>
        PurchaseValue == 0
            ? 0
            : Math.Round(Depreciation / PurchaseValue * 100, 2);
}

public sealed record AssetStatusSummary(
    AssetStatus Status,
    int Count);

public sealed record CategorySummary(
    Guid CategoryId,
    string Name,
    int AssetCount);

public sealed record DepartmentSummary(
    Guid DepartmentId,
    string Name,
    int EmployeeCount,
    int ActiveAllocations);

public sealed record DashboardResponse(
    DateTime GeneratedAt,
    int TotalAssets,
    int TotalCategories,
    int TotalDepartments,
    int TotalEmployees,
    int ActiveEmployees,
    int ActiveAllocations,
    int ReturnedAllocations,
    int OverdueAllocations,
    int ScheduledMaintenance,
    int InProgressMaintenance,
    int CompletedMaintenance,
    int CancelledMaintenance,
    int ExpiringWarranties,
    IReadOnlyList<CurrencySummary> Financials,
    IReadOnlyList<AssetStatusSummary> AssetStatuses,
    IReadOnlyList<CategorySummary> Categories,
    IReadOnlyList<DepartmentSummary> Departments);
