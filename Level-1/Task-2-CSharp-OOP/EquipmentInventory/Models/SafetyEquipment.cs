using EquipmentInventory.Enums;

namespace EquipmentInventory.Models;

public sealed class SafetyEquipment : Equipment
{
    public string SafetyStandard { get; }

    public string ProtectionType { get; }

    public override EquipmentCategory Category =>
        EquipmentCategory.Safety;

    public SafetyEquipment(
        string name,
        string description,
        decimal unitPrice,
        int quantity,
        string safetyStandard,
        string protectionType,
        int lowStockThreshold = 5)
        : base(
            name,
            description,
            unitPrice,
            quantity,
            lowStockThreshold)
    {
        if (string.IsNullOrWhiteSpace(safetyStandard))
        {
            throw new ArgumentException(
                "Safety standard is required.",
                nameof(safetyStandard));
        }

        if (string.IsNullOrWhiteSpace(protectionType))
        {
            throw new ArgumentException(
                "Protection type is required.",
                nameof(protectionType));
        }

        SafetyStandard = safetyStandard.Trim();
        ProtectionType = protectionType.Trim();
    }

    public override string GetSpecifications()
    {
        return $"Standard: {SafetyStandard} | " +
               $"Protection: {ProtectionType}";
    }
}