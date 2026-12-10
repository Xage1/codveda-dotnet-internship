using System.ComponentModel.DataAnnotations;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Models.ViewModels;

public sealed record OrganizationRow(
    Guid Id,
    string Name,
    string Reference,
    string Description,
    bool IsActive);

public sealed record OrganizationDirectoryModel(
    string Module,
    string Singular,
    IReadOnlyList<OrganizationRow> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    bool HasPreviousPage,
    bool HasNextPage);

public sealed class OrganizationFormModel
{
    public Guid? Id { get; set; }

    [StringLength(150)]
    public string? Name { get; set; }

    [StringLength(30)]
    public string? Code { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(30)]
    [Display(Name = "Employee number")]
    public string? EmployeeNumber { get; set; }

    [StringLength(100)]
    [Display(Name = "First name")]
    public string? FirstName { get; set; }

    [StringLength(100)]
    [Display(Name = "Last name")]
    public string? LastName { get; set; }

    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    [StringLength(30)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [StringLength(150)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [Display(Name = "Department")]
    public Guid DepartmentId { get; set; }
}

public sealed record OrganizationDetailsModel(
    Guid Id,
    string Module,
    string Singular,
    string Name,
    bool IsActive,
    IReadOnlyDictionary<string, string> Fields,
    IReadOnlyList<DepartmentResponse> TransferDepartments);
