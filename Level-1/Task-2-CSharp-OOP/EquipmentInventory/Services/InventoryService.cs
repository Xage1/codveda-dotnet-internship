using EquipmentInventory.Enums;
using EquipmentInventory.Exceptions;
using EquipmentInventory.Interfaces;
using EquipmentInventory.Models;

namespace EquipmentInventory.Services;

internal sealed class InventoryService : IInventoryService
{
    private readonly Dictionary<Guid, Equipment> _inventory = new();

    public Equipment AddEquipment(Equipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);

        if (!_inventory.TryAdd(equipment.Id, equipment))
        {
            throw new InvalidOperationException(
                $"Equipment '{equipment.Id}' already exists.");
        }

        return equipment;
    }

    public IReadOnlyList<Equipment> GetAllEquipment()
    {
        return _inventory.Values
            .OrderBy(equipment => equipment.Name)
            .ToList()
            .AsReadOnly();
    }

    public Equipment GetEquipmentById(Guid id)
    {
        if (!_inventory.TryGetValue(id, out Equipment? equipment))
        {
            throw new EquipmentNotFoundException(id);
        }

        return equipment;
    }

    public IReadOnlyList<Equipment> SearchEquipment(
        string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return GetAllEquipment();
        }

        searchTerm = searchTerm.Trim();

        return _inventory.Values
            .Where(equipment =>
                equipment.Name.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase)
                ||
                equipment.Description.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase)
                ||
                equipment.Category.ToString().Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(equipment => equipment.Name)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<Equipment> GetEquipmentByCategory(
        EquipmentCategory category)
    {
        return _inventory.Values
            .Where(equipment => equipment.Category == category)
            .OrderBy(equipment => equipment.Name)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<Equipment> GetEquipmentByStatus(
        EquipmentStatus status)
    {
        return _inventory.Values
            .Where(equipment => equipment.Status == status)
            .OrderBy(equipment => equipment.Name)
            .ToList()
            .AsReadOnly();
    }

    public void UpdateEquipment(
        Guid id,
        string name,
        string description,
        decimal unitPrice,
        int lowStockThreshold)
    {
        Equipment equipment = GetEquipmentById(id);

        equipment.UpdateDetails(
            name,
            description,
            unitPrice,
            lowStockThreshold);
    }

    public void DeleteEquipment(Guid id)
    {
        if (!_inventory.Remove(id))
        {
            throw new EquipmentNotFoundException(id);
        }
    }

    public void AddStock(Guid id, int quantity)
    {
        Equipment equipment = GetEquipmentById(id);

        equipment.AddStock(quantity);
    }

    public void RemoveStock(Guid id, int quantity)
    {
        Equipment equipment = GetEquipmentById(id);

        if (quantity > equipment.Quantity)
        {
            throw new InsufficientStockException(
                equipment.Id,
                equipment.Quantity,
                quantity);
        }

        equipment.RemoveStock(quantity);
    }

    public InventorySummary GetInventorySummary()
    {
        return new InventorySummary
        {
            TotalEquipmentTypes = _inventory.Count,

            TotalUnits = _inventory.Values
                .Sum(equipment => (long)equipment.Quantity),

            TotalInventoryValue = _inventory.Values
                .Sum(equipment => equipment.TotalValue),

            InStockItems = _inventory.Values
                .Count(equipment =>
                    equipment.Status == EquipmentStatus.InStock),

            LowStockItems = _inventory.Values
                .Count(equipment =>
                    equipment.Status == EquipmentStatus.LowStock),

            OutOfStockItems = _inventory.Values
                .Count(equipment =>
                    equipment.Status == EquipmentStatus.OutOfStock),

            ElectricalItems = _inventory.Values
                .Count(equipment =>
                    equipment.Category == EquipmentCategory.Electrical),

            MechanicalItems = _inventory.Values
                .Count(equipment =>
                    equipment.Category == EquipmentCategory.Mechanical),

            SafetyItems = _inventory.Values
                .Count(equipment =>
                    equipment.Category == EquipmentCategory.Safety)
        };
    }
}