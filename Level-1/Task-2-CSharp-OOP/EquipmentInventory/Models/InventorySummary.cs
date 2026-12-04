namespace EquipmentInventory.Models;

public sealed class InventorySummary
{
    public int TotalEquipmentTypes { get; init; }

    public long TotalUnits { get; init; }

    public decimal TotalInventoryValue { get; init; }

    public int InStockItems { get; init; }

    public int LowStockItems { get; init; }

    public int OutOfStockItems { get; init; }

    public int ElectricalItems { get; init; }

    public int MechanicalItems { get; init; }

    public int SafetyItems { get; init; }
}