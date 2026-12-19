using AssetManagement.Enums;

namespace AssetManagement.Models;

public sealed class Asset : BaseEntity
{
    public string AssetTag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? SerialNumber { get; set; }

    public string? Manufacturer { get; set; }

    public string? ModelNumber { get; set; }

    public string? Supplier { get; set; }

    public string? Location { get; set; }

    public decimal PurchaseCost { get; set; }

    public decimal CurrentValue { get; set; }

    public string Currency { get; set; } = "KES";

    public DateOnly? PurchaseDate { get; set; }

    public DateOnly? WarrantyExpiryDate { get; set; }

    public AssetStatus Status { get; set; }
        = AssetStatus.Available;

    public AssetCondition Condition { get; set; }
        = AssetCondition.New;

    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public ICollection<AssetAllocation> Allocations { get; set; }
        = new List<AssetAllocation>();

    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; }
        = new List<MaintenanceRecord>();
}
