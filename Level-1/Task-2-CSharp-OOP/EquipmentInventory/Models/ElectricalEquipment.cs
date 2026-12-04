using EquipmentInventory.Enums;

namespace EquipmentInventory.Models;

public sealed class ElectricalEquipment : Equipment
{
    public double Voltage { get; }

    public double PowerRatingWatts { get; }

    public override EquipmentCategory Category =>
        EquipmentCategory.Electrical;

    public ElectricalEquipment(
        string name,
        string description,
        decimal unitPrice,
        int quantity,
        double voltage,
        double powerRatingWatts,
        int lowStockThreshold = 5)
        : base(
            name,
            description,
            unitPrice,
            quantity,
            lowStockThreshold)
    {
        if (!double.IsFinite(voltage) || voltage <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(voltage),
                "Voltage must be finite and positive.");
        }

        if (!double.IsFinite(powerRatingWatts) ||
            powerRatingWatts < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(powerRatingWatts),
                "Power rating must be finite and non-negative.");
        }

        Voltage = voltage;
        PowerRatingWatts = powerRatingWatts;
    }

    public override string GetSpecifications()
    {
        return $"Voltage: {Voltage:N0} V | " +
               $"Power: {PowerRatingWatts:N0} W";
    }
}