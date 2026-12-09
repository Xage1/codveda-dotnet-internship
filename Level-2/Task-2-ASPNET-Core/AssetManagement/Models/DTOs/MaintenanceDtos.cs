using AssetManagement.Enums;

namespace AssetManagement.Models.DTOs;

public sealed record MaintenanceRequest(
    Guid AssetId,
    string Title,
    MaintenanceType Type,
    DateTimeOffset ScheduledAt,
    string? Description = null,
    string? ServiceProvider = null,
    string? Notes = null);

public sealed record CompleteMaintenanceRequest(
    decimal Cost,
    AssetCondition Condition,
    string? Notes = null);

public sealed record MaintenanceResponse(
    Guid Id,
    Guid AssetId,
    string Title,
    string? Description,
    MaintenanceType Type,
    MaintenanceStatus Status,
    string? ServiceProvider,
    decimal Cost,
    DateTime ScheduledAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    string? Notes);
