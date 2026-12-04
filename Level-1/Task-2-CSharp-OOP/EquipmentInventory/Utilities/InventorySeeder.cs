using EquipmentInventory.Interfaces;
using EquipmentInventory.Models;

namespace EquipmentInventory.Utilities;

internal static class InventorySeeder
{
    public static void Seed(IInventoryService inventory)
    {
        inventory.AddEquipment(
            new ElectricalEquipment(
                name: "Industrial Electric Drill",
                description: "Heavy-duty electric drill",
                unitPrice: 8500m,
                quantity: 12,
                voltage: 240,
                powerRatingWatts: 1200));

        inventory.AddEquipment(
            new MechanicalEquipment(
                name: "Hydraulic Bottle Jack",
                description: "Hydraulic lifting equipment",
                unitPrice: 6500m,
                quantity: 8,
                material: "Steel",
                loadCapacityKg: 5000));

        inventory.AddEquipment(
            new SafetyEquipment(
                name: "Industrial Safety Helmet",
                description: "Protective industrial headgear",
                unitPrice: 1200m,
                quantity: 4,
                safetyStandard: "EN 397",
                protectionType: "Head Protection"));
    }
}