using AssetManagement.Models;
using AssetManagement.Models.DTOs;

namespace AssetManagement.Utilities;

public static class EmployeeMappings
{
    public static EmployeeResponse ToResponse(
        this Employee entity)
    {
        return new EmployeeResponse(
            entity.Id,
            entity.EmployeeNumber,
            entity.FirstName,
            entity.LastName,
            entity.Email,
            entity.PhoneNumber,
            entity.JobTitle,
            entity.DepartmentId,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);
    }
}
