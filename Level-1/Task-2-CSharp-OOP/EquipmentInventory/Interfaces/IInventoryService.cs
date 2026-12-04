using EquipmentInventory.Enums;
using EquipmentInventory.Models;

namespace EquipmentInventory.Interfaces;

public interface IInventoryService
{
    Equipment AddEquipment(Equipment equipment);

    IReadOnlyList<Equipment> GetAllEquipment();

    Equipment GetEquipmentById(Guid id);

    IReadOnlyList<Equipment> SearchEquipment(string searchTerm);

    IReadOnlyList<Equipment> GetEquipmentByCategory(
        EquipmentCategory category);

    IReadOnlyList<Equipment> GetEquipmentByStatus(
        EquipmentStatus status);

    void UpdateEquipment(
        Guid id,
        string name,
        string description,
        decimal unitPrice,
        int lowStockThreshold);

    void DeleteEquipment(Guid id);

    void AddStock(Guid id, int quantity);

    void RemoveStock(Guid id, int quantity);

    InventorySummary GetInventorySummary();
}