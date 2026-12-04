using EquipmentInventory.Interfaces;
using EquipmentInventory.Presentation;
using EquipmentInventory.Services;
using EquipmentInventory.Utilities;
using EquipmentInventory.Verification;

if (args.Contains(
        "--verify",
        StringComparer.OrdinalIgnoreCase))
{
    ServiceVerification.Run();
    return;
}

IInventoryService inventory = new InventoryService();

if (!args.Contains(
        "--empty",
        StringComparer.OrdinalIgnoreCase))
{
    InventorySeeder.Seed(inventory);
}

InventoryConsole application = new(inventory);

application.Run();