namespace AssetManagement.Exceptions;

public sealed class EntityNotFoundException : BusinessException
{
    public EntityNotFoundException(string entityName, Guid id)
        : base(
            $"{entityName} with ID '{id}' was not found.",
            "ENTITY_NOT_FOUND")
    {
        EntityName = entityName;
        EntityId = id;
    }

    public string EntityName { get; }

    public Guid EntityId { get; }
}
