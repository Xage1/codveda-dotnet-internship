using AssetManagement.Enums;

namespace AssetManagement.Models;

public sealed class AssetAllocation : BaseEntity
{
    public Guid AssetId { get; set; }

    public Asset Asset { get; set; } = null!;

    public Guid EmployeeId { get; set; }

    public Employee Employee { get; set; } = null!;

    public DateTime AllocatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ExpectedReturnAt { get; set; }

    public DateTime? ReturnedAt { get; set; }

    public AssetCondition ConditionAtAllocation { get; set; }

    public AssetCondition? ConditionAtReturn { get; set; }

    public string? AllocationNotes { get; set; }

    public string? ReturnNotes { get; set; }
}
