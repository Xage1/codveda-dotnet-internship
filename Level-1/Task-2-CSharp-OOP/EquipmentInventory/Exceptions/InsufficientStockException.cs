namespace EquipmentInventory.Exceptions;

public sealed class InsufficientStockException : Exception
{
    public Guid EquipmentId { get; }

    public int AvailableQuantity { get; }

    public int RequestedQuantity { get; }

    public InsufficientStockException(
        Guid equipmentId,
        int availableQuantity,
        int requestedQuantity)
        : base(
            $"Insufficient stock. Available: {availableQuantity}, " +
            $"Requested: {requestedQuantity}.")
    {
        EquipmentId = equipmentId;
        AvailableQuantity = availableQuantity;
        RequestedQuantity = requestedQuantity;
    }
}