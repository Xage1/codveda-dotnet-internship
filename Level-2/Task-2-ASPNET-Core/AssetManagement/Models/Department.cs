namespace AssetManagement.Models;

public sealed class Department : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Location { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; }
        = new List<Employee>();
}
