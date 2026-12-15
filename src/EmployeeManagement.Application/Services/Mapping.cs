using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Services;

/// <summary>
/// Hand-written mapping. A mapper library would hide these few lines behind reflection and
/// a configuration step; at this size explicit code is easier to read and to debug.
/// </summary>
public static class Mapping
{
    public static EmployeeResponse ToResponse(this Employee e) => new()
    {
        Id = e.Id,
        FirstName = e.FirstName,
        LastName = e.LastName,
        FullName = e.FullName,
        Email = e.Email,
        PhoneNumber = e.PhoneNumber,
        JobTitle = e.JobTitle,
        Salary = e.Salary,
        HireDate = e.HireDate,
        Status = e.Status.ToString(),
        DepartmentId = e.DepartmentId,
        DepartmentName = e.Department?.Name ?? string.Empty
    };

    public static DepartmentResponse ToResponse(this Department d, int employeeCount) => new()
    {
        Id = d.Id,
        Name = d.Name,
        Code = d.Code,
        Description = d.Description,
        EmployeeCount = employeeCount
    };
}
