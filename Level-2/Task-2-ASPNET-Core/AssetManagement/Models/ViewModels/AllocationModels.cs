using System.ComponentModel.DataAnnotations;
using AssetManagement.Enums;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Models.ViewModels;

public sealed class AllocationFormModel
{
    [Display(Name = "Asset")]
    public Guid AssetId { get; set; }

    [Display(Name = "Employee")]
    public Guid EmployeeId { get; set; }

    [Display(Name = "Expected return date (UTC)")]
    public DateTime? ExpectedReturnAt { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed class AssetReturnFormModel
{
    [Display(Name = "Condition at return")]
    public AssetCondition Condition { get; set; }
        = AssetCondition.Good;

    [StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed record AllocationDirectoryModel(
    IReadOnlyList<AllocationResponse> Items,
    IReadOnlyDictionary<Guid, string> AssetNames,
    IReadOnlyDictionary<Guid, string> EmployeeNames,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool OverdueOnly,
    DateTime GeneratedAt);

public sealed record AllocationDetailsModel(
    AllocationResponse Allocation,
    AssetResponse Asset,
    EmployeeResponse Employee,
    DateTime GeneratedAt);
