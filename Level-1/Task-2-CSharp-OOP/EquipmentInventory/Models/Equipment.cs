using EquipmentInventory.Enums;

namespace EquipmentInventory.Models;

public abstract class Equipment
{
    public Guid Id { get; }

    public string Name { get; private set; }

    public string Description { get; private set; }

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public int LowStockThreshold { get; private set; }

    public DateTime CreatedAt { get; }

    public DateTime UpdatedAt { get; private set; }

    public abstract EquipmentCategory Category { get; }

    public decimal TotalValue => UnitPrice * Quantity;

    public EquipmentStatus Status =>
        Quantity == 0
            ? EquipmentStatus.OutOfStock
            : Quantity <= LowStockThreshold
                ? EquipmentStatus.LowStock
                : EquipmentStatus.InStock;

    protected Equipment(
        string name,
        string description,
        decimal unitPrice,
        int quantity,
        int lowStockThreshold = 5)
    {
        ValidateDetails(name, unitPrice, lowStockThreshold);

        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity cannot be negative.");
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LowStockThreshold = lowStockThreshold;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDetails(
        string name,
        string description,
        decimal unitPrice,
        int lowStockThreshold)
    {
        ValidateDetails(name, unitPrice, lowStockThreshold);

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        UnitPrice = unitPrice;
        LowStockThreshold = lowStockThreshold;

        UpdatedAt = DateTime.UtcNow;
    }

    public void AddStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Stock quantity must be greater than zero.");
        }

        Quantity = checked(Quantity + quantity);
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Stock quantity must be greater than zero.");
        }

        if (quantity > Quantity)
        {
            throw new InvalidOperationException(
                "Insufficient stock available.");
        }

        Quantity -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateDetails(
        string name,
        decimal unitPrice,
        int lowStockThreshold)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Equipment name is required.",
                nameof(name));
        }

        if (unitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(unitPrice),
                "Unit price cannot be negative.");
        }

        if (lowStockThreshold < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lowStockThreshold),
                "Low stock threshold cannot be negative.");
        }
    }

    public abstract string GetSpecifications();

    public virtual string GetDetails()
    {
        return
            $"ID: {Id}\n" +
            $"Name: {Name}\n" +
            $"Description: {Description}\n" +
            $"Category: {Category}\n" +
            $"Unit Price: KES {UnitPrice:N2}\n" +
            $"Quantity: {Quantity}\n" +
            $"Stock Status: {Status}\n" +
            $"Total Value: KES {TotalValue:N2}\n" +
            $"Specifications: {GetSpecifications()}";
    }
}