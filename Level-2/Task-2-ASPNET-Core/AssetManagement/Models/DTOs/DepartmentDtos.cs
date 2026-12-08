namespace AssetManagement.Models.DTOs;

public sealed record DepartmentRequest(
    string Name,
    string Code,
    string? Description = null,
    string? Location = null);

public sealed record DepartmentResponse(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    string? Location,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);
