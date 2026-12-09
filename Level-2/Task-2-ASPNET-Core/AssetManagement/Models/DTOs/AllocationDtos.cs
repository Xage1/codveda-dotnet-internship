using AssetManagement.Enums;

namespace AssetManagement.Models.DTOs;

public sealed record AllocationRequest(
    Guid AssetId,
    Guid EmployeeId,
    DateTimeOffset? ExpectedReturnAt = null,
    string? Notes = null);

public sealed record ReturnAssetRequest(
    AssetCondition Condition,
    string? Notes = null);

public sealed record AllocationResponse(
    Guid Id,
    Guid AssetId,
    Guid EmployeeId,
    DateTime AllocatedAt,
    DateTime? ExpectedReturnAt,
    DateTime? ReturnedAt,
    AssetCondition ConditionAtAllocation,
    AssetCondition? ConditionAtReturn,
    string? AllocationNotes,
    string? ReturnNotes)
{
    public bool IsActive => ReturnedAt is null;
}
