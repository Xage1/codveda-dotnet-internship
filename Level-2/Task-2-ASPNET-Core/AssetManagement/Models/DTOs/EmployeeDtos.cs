namespace AssetManagement.Models.DTOs;

public sealed record EmployeeRequest(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId,
    string? PhoneNumber = null,
    string? JobTitle = null);

public sealed record EmployeeResponse(
    Guid Id,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? JobTitle,
    Guid DepartmentId,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public string FullName => $"{FirstName} {LastName}";
}
