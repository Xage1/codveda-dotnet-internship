using EquipmentInventory.Enums;
using EquipmentInventory.Exceptions;
using EquipmentInventory.Interfaces;
using EquipmentInventory.Models;
using EquipmentInventory.Services;
namespace EquipmentInventory.Verification;

internal static class ServiceVerification
{
    public static void Run()
    {
        Console.Title = "Equipment Inventory Manager";
        
        IInventoryService inventory = new InventoryService();
        
        int passed = 0;
        int failed = 0;
        
        void RunTest(string name, Action test)
        {
            try
            {
                test();
        
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] {name}");
        
                passed++;
            }
            catch (Exception exception)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] {name}");
                Console.WriteLine($"       {exception.Message}");
        
                failed++;
            }
            finally
            {
                Console.ResetColor();
            }
        }
        
        void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
        
        void ExpectException<TException>(Action action)
            where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
        
            throw new InvalidOperationException(
                $"Expected {typeof(TException).Name} was not thrown.");
        }
        
        Console.ForegroundColor = ConsoleColor.Cyan;
        
        Console.WriteLine("========================================");
        Console.WriteLine(" EQUIPMENT INVENTORY MANAGER");
        Console.WriteLine(" Codveda .NET Internship");
        Console.WriteLine(" Inventory Service Verification");
        Console.WriteLine("========================================");
        
        Console.ResetColor();
        
        Equipment drill = new ElectricalEquipment(
            name: "Industrial Electric Drill",
            description: "Heavy-duty electric drill",
            unitPrice: 8500m,
            quantity: 12,
            voltage: 240,
            powerRatingWatts: 1200);
        
        Equipment jack = new MechanicalEquipment(
            name: "Hydraulic Bottle Jack",
            description: "Hydraulic lifting equipment",
            unitPrice: 6500m,
            quantity: 8,
            material: "Steel",
            loadCapacityKg: 5000);
        
        Equipment helmet = new SafetyEquipment(
            name: "Industrial Safety Helmet",
            description: "Protective industrial headgear",
            unitPrice: 1200m,
            quantity: 4,
            safetyStandard: "EN 397",
            protectionType: "Head Protection");
        
        Console.WriteLine("\n========== SERVICE TESTS ==========\n");
        
        RunTest("Register electrical equipment", () =>
        {
            inventory.AddEquipment(drill);
        
            Assert(
                inventory.GetEquipmentById(drill.Id) == drill,
                "Electrical equipment was not registered.");
        });
        
        RunTest("Register mechanical equipment", () =>
        {
            inventory.AddEquipment(jack);
        
            Assert(
                inventory.GetEquipmentById(jack.Id) == jack,
                "Mechanical equipment was not registered.");
        });
        
        RunTest("Register safety equipment", () =>
        {
            inventory.AddEquipment(helmet);
        
            Assert(
                inventory.GetEquipmentById(helmet.Id) == helmet,
                "Safety equipment was not registered.");
        });
        
        RunTest("Retrieve all equipment", () =>
        {
            Assert(
                inventory.GetAllEquipment().Count == 3,
                "Expected three equipment records.");
        });
        
        RunTest("Search equipment by name", () =>
        {
            var results = inventory.SearchEquipment("drill");
        
            Assert(
                results.Count == 1 && results[0].Id == drill.Id,
                "Search returned incorrect results.");
        });
        
        RunTest("Case-insensitive search", () =>
        {
            Assert(
                inventory.SearchEquipment("DRILL").Count == 1,
                "Case-insensitive search failed.");
        });
        
        RunTest("Filter by category", () =>
        {
            var results = inventory.GetEquipmentByCategory(
                EquipmentCategory.Electrical);
        
            Assert(
                results.Count == 1 && results[0].Id == drill.Id,
                "Category filtering failed.");
        });
        
        RunTest("Filter by stock status", () =>
        {
            var results = inventory.GetEquipmentByStatus(
                EquipmentStatus.LowStock);
        
            Assert(
                results.Count == 1 && results[0].Id == helmet.Id,
                "Stock status filtering failed.");
        });
        
        RunTest("Add equipment stock", () =>
        {
            inventory.AddStock(drill.Id, 5);
        
            Assert(
                drill.Quantity == 17,
                "Expected quantity of 17.");
        });
        
        RunTest("Remove equipment stock", () =>
        {
            inventory.RemoveStock(drill.Id, 3);
        
            Assert(
                drill.Quantity == 14,
                "Expected quantity of 14.");
        });
        
        RunTest("Reject insufficient stock operation", () =>
        {
            ExpectException<InsufficientStockException>(() =>
                inventory.RemoveStock(drill.Id, 100));
        
            Assert(
                drill.Quantity == 14,
                "Rejected operation changed the quantity.");
        });
        
        RunTest("Reject invalid stock quantity", () =>
        {
            ExpectException<ArgumentOutOfRangeException>(() =>
                inventory.AddStock(drill.Id, -5));
        
            Assert(
                drill.Quantity == 14,
                "Invalid operation changed the quantity.");
        });
        
        RunTest("Reject duplicate equipment", () =>
        {
            ExpectException<InvalidOperationException>(() =>
                inventory.AddEquipment(drill));
        });
        
        RunTest("Handle equipment not found", () =>
        {
            ExpectException<EquipmentNotFoundException>(() =>
                inventory.GetEquipmentById(Guid.NewGuid()));
        });
        
        RunTest("Update equipment details", () =>
        {
            inventory.UpdateEquipment(
                drill.Id,
                "Industrial Electric Drill",
                "Updated heavy-duty electric drill",
                9000m,
                5);
        
            Assert(
                drill.UnitPrice == 9000m &&
                drill.Description == "Updated heavy-duty electric drill",
                "Equipment update failed.");
        });
        
        RunTest("Generate inventory summary", () =>
        {
            InventorySummary summary = inventory.GetInventorySummary();
        
            Assert(
                summary.TotalEquipmentTypes == 3,
                "Incorrect equipment count.");
        
            Assert(
                summary.TotalUnits == 26,
                "Incorrect total quantity.");
        
            Assert(
                summary.TotalInventoryValue == 182800m,
                "Incorrect inventory valuation.");
        
            Assert(
                summary.LowStockItems == 1,
                "Incorrect low stock count.");
        });
        
        RunTest("Delete equipment", () =>
        {
            inventory.DeleteEquipment(jack.Id);
        
            Assert(
                inventory.GetAllEquipment().Count == 2,
                "Equipment deletion failed.");
        
            ExpectException<EquipmentNotFoundException>(() =>
                inventory.GetEquipmentById(jack.Id));
        });
        
        RunTest("Detect out-of-stock equipment", () =>
        {
            inventory.RemoveStock(helmet.Id, 4);
        
            Assert(
                helmet.Status == EquipmentStatus.OutOfStock,
                "Out-of-stock status was not detected.");
        });
        
        Console.WriteLine("\n========== FINAL INVENTORY ==========\n");
        
        foreach (Equipment equipment in inventory.GetAllEquipment())
        {
            Console.WriteLine(equipment.GetDetails());
            Console.WriteLine(new string('-', 50));
        }
        
        InventorySummary finalSummary = inventory.GetInventorySummary();
        
        Console.WriteLine("\n========== INVENTORY SUMMARY ==========");
        
        Console.WriteLine(
            $"Equipment types: {finalSummary.TotalEquipmentTypes}");
        
        Console.WriteLine(
            $"Total units: {finalSummary.TotalUnits}");
        
        Console.WriteLine(
            $"Total value: KES {finalSummary.TotalInventoryValue:N2}");
        
        Console.WriteLine(
            $"In stock: {finalSummary.InStockItems}");
        
        Console.WriteLine(
            $"Low stock: {finalSummary.LowStockItems}");
        
        Console.WriteLine(
            $"Out of stock: {finalSummary.OutOfStockItems}");
        
        Console.WriteLine("\n========== TEST SUMMARY ==========");
        
        Console.WriteLine($"Total tests: {passed + failed}");
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Passed: {passed}");
        
        Console.ForegroundColor = failed == 0
            ? ConsoleColor.Green
            : ConsoleColor.Red;
        
        Console.WriteLine($"Failed: {failed}");
        
        Console.ResetColor();
        
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
