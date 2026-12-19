using System.ComponentModel.DataAnnotations;
using AssetManagement.Enums;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Models.ViewModels;

public sealed class MaintenanceFormModel
{
    [Display(Name = "Asset")]
    public Guid AssetId { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Maintenance type")]
    public MaintenanceType? Type { get; set; }

    [Required]
    [Display(Name = "Scheduled date and time (UTC)")]
    public DateTime? ScheduledAt { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(200)]
    [Display(Name = "Service provider")]
    public string? ServiceProvider { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed class CompleteMaintenanceFormModel
{
    [Required]
    [Display(Name = "Actual maintenance cost")]
    public decimal? Cost { get; set; }

    [Required]
    [Display(Name = "Asset condition after maintenance")]
    public AssetCondition? Condition { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed record MaintenanceDirectoryRow(
    MaintenanceResponse Record,
    string AssetTag,
    string AssetName);

public sealed record MaintenanceDirectoryModel(
    IReadOnlyList<MaintenanceDirectoryRow> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages,
    MaintenanceStatus? Status,
    MaintenanceType? Type,
    Guid? AssetId,
    DateTime GeneratedAt);

public sealed record MaintenanceDetailsModel(
    MaintenanceResponse Record,
    AssetResponse Asset,
    DateTime GeneratedAt);

public sealed record MaintenanceAssetOption(
    Guid Id,
    string Label);
