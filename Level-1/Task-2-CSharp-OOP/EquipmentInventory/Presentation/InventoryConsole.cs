using EquipmentInventory.Enums;
using EquipmentInventory.Exceptions;
using EquipmentInventory.Interfaces;
using EquipmentInventory.Models;
using EquipmentInventory.Utilities;

namespace EquipmentInventory.Presentation;

internal sealed class InventoryConsole
{
    private readonly IInventoryService _inventory;

    public InventoryConsole(IInventoryService inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        _inventory = inventory;
    }

    public void Run()
    {
        Console.Title = "Equipment Inventory Manager";

        bool running = true;

        while (running)
        {
            try
            {
                DisplayMenu();

                int choice = InputValidator.ReadInt(
                    "Select an option: ", 0, 10);

                Console.WriteLine();

                switch (choice)
                {
                    case 1:
                        RegisterEquipment();
                        break;

                    case 2:
                        DisplayEquipment(
                            _inventory.GetAllEquipment());
                        break;

                    case 3:
                        SearchEquipment();
                        break;

                    case 4:
                        FilterByCategory();
                        break;

                    case 5:
                        FilterByStatus();
                        break;

                    case 6:
                        UpdateEquipment();
                        break;

                    case 7:
                        AddStock();
                        break;

                    case 8:
                        RemoveStock();
                        break;

                    case 9:
                        DeleteEquipment();
                        break;

                    case 10:
                        DisplaySummary();
                        break;

                    case 0:
                        running = false;
                        break;
                }
            }
            catch (EndOfStreamException)
            {
                running = false;
            }
            catch (EquipmentNotFoundException exception)
            {
                InputValidator.ShowError(exception.Message);
            }
            catch (InsufficientStockException exception)
            {
                InputValidator.ShowError(exception.Message);
            }
            catch (ArgumentException exception)
            {
                InputValidator.ShowError(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                InputValidator.ShowError(exception.Message);
            }
            catch (OverflowException)
            {
                InputValidator.ShowError(
                    "The operation exceeds supported numeric limits.");
            }

            if (running)
            {
                Console.WriteLine(
                    "\nPress Enter to return to the menu...");

                if (Console.ReadLine() is null)
                {
                    running = false;
                }
            }
        }

        Console.WriteLine(
            "\nThank you for using Equipment Inventory Manager.");
    }

    private static void DisplayMenu()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;

        Console.WriteLine(
            "\n========================================");

        Console.WriteLine(
            "     EQUIPMENT INVENTORY MANAGER");

        Console.WriteLine(
            "     Codveda .NET Internship");

        Console.WriteLine(
            "========================================");

        Console.ResetColor();

        Console.WriteLine(" 1. Register equipment");
        Console.WriteLine(" 2. View all equipment");
        Console.WriteLine(" 3. Search equipment");
        Console.WriteLine(" 4. Filter by category");
        Console.WriteLine(" 5. Filter by stock status");
        Console.WriteLine(" 6. Update equipment");
        Console.WriteLine(" 7. Add stock");
        Console.WriteLine(" 8. Remove stock");
        Console.WriteLine(" 9. Delete equipment");
        Console.WriteLine("10. Inventory summary");
        Console.WriteLine(" 0. Exit");

        Console.WriteLine(
            "----------------------------------------");
    }

    private void RegisterEquipment()
    {
        Console.WriteLine(
            "========== REGISTER EQUIPMENT ==========");

        EquipmentCategory category = SelectCategory();

        string name = InputValidator.ReadRequiredString(
            "Equipment name: ");

        string description = InputValidator.ReadOptionalString(
            "Description: ");

        decimal price = InputValidator.ReadDecimal(
            "Unit price (KES): ");

        int quantity = InputValidator.ReadInt(
            "Initial quantity: ", 0);

        int threshold = InputValidator.ReadInt(
            "Low stock threshold: ", 0);

        Equipment equipment = category switch
        {
            EquipmentCategory.Electrical =>
                new ElectricalEquipment(
                    name,
                    description,
                    price,
                    quantity,
                    InputValidator.ReadDouble(
                        "Voltage (V): ", 0.000001),
                    InputValidator.ReadDouble(
                        "Power rating (W): "),
                    threshold),

            EquipmentCategory.Mechanical =>
                new MechanicalEquipment(
                    name,
                    description,
                    price,
                    quantity,
                    InputValidator.ReadRequiredString(
                        "Material: "),
                    InputValidator.ReadDouble(
                        "Load capacity (kg): "),
                    threshold),

            EquipmentCategory.Safety =>
                new SafetyEquipment(
                    name,
                    description,
                    price,
                    quantity,
                    InputValidator.ReadRequiredString(
                        "Safety standard: "),
                    InputValidator.ReadRequiredString(
                        "Protection type: "),
                    threshold),

            _ => throw new InvalidOperationException(
                "Unsupported equipment category.")
        };

        _inventory.AddEquipment(equipment);

        InputValidator.ShowSuccess(
            $"'{equipment.Name}' registered successfully.");

        Console.WriteLine($"Equipment ID: {equipment.Id}");
    }

    private static void DisplayEquipment(
        IReadOnlyList<Equipment> equipment)
    {
        if (equipment.Count == 0)
        {
            Console.WriteLine("No equipment records found.");
            return;
        }

        Console.WriteLine(
            $"\n========== EQUIPMENT ({equipment.Count}) ==========");

        foreach (Equipment item in equipment)
        {
            Console.WriteLine(item.GetDetails());

            Console.WriteLine(new string('-', 55));
        }
    }

    private void SearchEquipment()
    {
        string searchTerm =
            InputValidator.ReadRequiredString(
                "Enter equipment name or keyword: ");

        DisplayEquipment(
            _inventory.SearchEquipment(searchTerm));
    }

    private static EquipmentCategory SelectCategory()
    {
        Console.WriteLine("\n1. Electrical");
        Console.WriteLine("2. Mechanical");
        Console.WriteLine("3. Safety");

        return (EquipmentCategory)InputValidator.ReadInt(
            "Select category: ", 1, 3);
    }

    private void FilterByCategory()
    {
        EquipmentCategory category = SelectCategory();

        DisplayEquipment(
            _inventory.GetEquipmentByCategory(category));
    }

    private void FilterByStatus()
    {
        Console.WriteLine("1. In stock");
        Console.WriteLine("2. Low stock");
        Console.WriteLine("3. Out of stock");

        EquipmentStatus status =
            (EquipmentStatus)InputValidator.ReadInt(
                "Select stock status: ", 1, 3);

        DisplayEquipment(
            _inventory.GetEquipmentByStatus(status));
    }

    private Equipment? SelectEquipment()
    {
        IReadOnlyList<Equipment> items =
            _inventory.GetAllEquipment();

        if (items.Count == 0)
        {
            Console.WriteLine("Inventory is empty.");
            return null;
        }

        Console.WriteLine(
            "\n========== SELECT EQUIPMENT ==========");

        for (int i = 0; i < items.Count; i++)
        {
            Equipment item = items[i];

            Console.WriteLine(
                $"{i + 1}. {item.Name} " +
                $"| Qty: {item.Quantity} " +
                $"| KES {item.UnitPrice:N2}");
        }

        Console.WriteLine("0. Cancel");

        int choice = InputValidator.ReadInt(
            "Select equipment: ", 0, items.Count);

        return choice == 0
            ? null
            : items[choice - 1];
    }

    private void UpdateEquipment()
    {
        Equipment? equipment = SelectEquipment();

        if (equipment is null)
        {
            return;
        }

        Console.WriteLine(
            $"\nUpdating: {equipment.Name}");

        Console.WriteLine(equipment.GetDetails());

        string name = InputValidator.ReadRequiredString(
            "New name: ");

        string description = InputValidator.ReadOptionalString(
            "New description: ");

        decimal price = InputValidator.ReadDecimal(
            "New unit price (KES): ");

        int threshold = InputValidator.ReadInt(
            "New low stock threshold: ", 0);

        _inventory.UpdateEquipment(
            equipment.Id,
            name,
            description,
            price,
            threshold);

        InputValidator.ShowSuccess(
            "Equipment updated successfully.");
    }

    private void AddStock()
    {
        Equipment? equipment = SelectEquipment();

        if (equipment is null)
        {
            return;
        }

        int quantity = InputValidator.ReadInt(
            "Quantity to add: ", 1);

        _inventory.AddStock(equipment.Id, quantity);

        InputValidator.ShowSuccess(
            $"Stock updated. Available: {equipment.Quantity}");
    }

    private void RemoveStock()
    {
        Equipment? equipment = SelectEquipment();

        if (equipment is null)
        {
            return;
        }

        int quantity = InputValidator.ReadInt(
            "Quantity to remove: ", 1);

        _inventory.RemoveStock(equipment.Id, quantity);

        InputValidator.ShowSuccess(
            $"Stock updated. Available: {equipment.Quantity}");
    }

    private void DeleteEquipment()
    {
        Equipment? equipment = SelectEquipment();

        if (equipment is null)
        {
            return;
        }

        bool confirmed = InputValidator.ReadConfirmation(
            $"Delete '{equipment.Name}'?");

        if (!confirmed)
        {
            Console.WriteLine("Deletion cancelled.");
            return;
        }

        _inventory.DeleteEquipment(equipment.Id);

        InputValidator.ShowSuccess(
            "Equipment deleted successfully.");
    }

    private void DisplaySummary()
    {
        InventorySummary summary =
            _inventory.GetInventorySummary();

        Console.ForegroundColor = ConsoleColor.Cyan;

        Console.WriteLine(
            "========== INVENTORY SUMMARY ==========");

        Console.ResetColor();

        Console.WriteLine(
            $"Equipment types: {summary.TotalEquipmentTypes}");

        Console.WriteLine(
            $"Total units: {summary.TotalUnits}");

        Console.WriteLine(
            $"Total value: KES {summary.TotalInventoryValue:N2}");

        Console.WriteLine("\n---------- STOCK STATUS ----------");

        Console.ForegroundColor = ConsoleColor.Green;

        Console.WriteLine(
            $"In stock: {summary.InStockItems}");

        Console.ForegroundColor = ConsoleColor.Yellow;

        Console.WriteLine(
            $"Low stock: {summary.LowStockItems}");

        Console.ForegroundColor = ConsoleColor.Red;

        Console.WriteLine(
            $"Out of stock: {summary.OutOfStockItems}");

        Console.ResetColor();

        Console.WriteLine("\n---------- CATEGORIES ----------");

        Console.WriteLine(
            $"Electrical: {summary.ElectricalItems}");

        Console.WriteLine(
            $"Mechanical: {summary.MechanicalItems}");

        Console.WriteLine(
            $"Safety: {summary.SafetyItems}");
    }
}