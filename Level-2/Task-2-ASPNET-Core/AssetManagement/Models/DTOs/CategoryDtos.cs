namespace AssetManagement.Models.DTOs;

public sealed record CategoryRequest(
    string Name,
    string? Description = null);

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);
