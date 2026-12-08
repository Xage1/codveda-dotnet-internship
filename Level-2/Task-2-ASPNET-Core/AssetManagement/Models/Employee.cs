namespace AssetManagement.Models;

public sealed class Employee : BaseEntity
{
    public string EmployeeNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string? JobTitle { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public ICollection<AssetAllocation> Allocations { get; set; }
        = new List<AssetAllocation>();
}
