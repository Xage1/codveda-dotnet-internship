using EquipmentInventory.Enums;

namespace EquipmentInventory.Models;

public sealed class MechanicalEquipment : Equipment
{
    public string Material { get; }

    public double LoadCapacityKg { get; }

    public override EquipmentCategory Category =>
        EquipmentCategory.Mechanical;

    public MechanicalEquipment(
        string name,
        string description,
        decimal unitPrice,
        int quantity,
        string material,
        double loadCapacityKg,
        int lowStockThreshold = 5)
        : base(
            name,
            description,
            unitPrice,
            quantity,
            lowStockThreshold)
    {
        if (string.IsNullOrWhiteSpace(material))
        {
            throw new ArgumentException(
                "Material is required.",
                nameof(material));
        }

        if (!double.IsFinite(loadCapacityKg) ||
            loadCapacityKg < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(loadCapacityKg));
        }

        Material = material.Trim();
        LoadCapacityKg = loadCapacityKg;
    }

    public override string GetSpecifications()
    {
        return $"Material: {Material} | " +
               $"Load Capacity: {LoadCapacityKg:N2} kg";
    }
}