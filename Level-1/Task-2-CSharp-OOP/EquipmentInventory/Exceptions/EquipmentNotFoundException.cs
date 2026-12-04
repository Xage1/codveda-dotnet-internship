namespace EquipmentInventory.Exceptions;

public sealed class EquipmentNotFoundException : Exception
{
    public Guid EquipmentId { get; }

    public EquipmentNotFoundException(Guid equipmentId)
        : base($"Equipment with ID '{equipmentId}' was not found.")
    {
        EquipmentId = equipmentId;
    }
}