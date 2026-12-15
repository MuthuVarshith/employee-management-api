using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Domain.Enums;

namespace EmployeeManagement.Application.DTOs;

public class CreateEmployeeRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [Required, MaxLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    [Range(0, 100_000_000, ErrorMessage = "Salary must be zero or greater.")]
    public decimal Salary { get; set; }

    [Required]
    public DateTime HireDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "A valid department is required.")]
    public int DepartmentId { get; set; }
}

public class UpdateEmployeeRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string LastName { get; set; } = string.Empty;

    [Phone, MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [Required, MaxLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    [Range(0, 100_000_000)]
    public decimal Salary { get; set; }

    public EmployeeStatus Status { get; set; }

    [Range(1, int.MaxValue)]
    public int DepartmentId { get; set; }
}

public class EmployeeResponse
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime HireDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}

/// <summary>Query string binding for search, filter, sort and pagination.</summary>
public class EmployeeQuery
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;
    private int _page = 1;

    public string? Search { get; set; }
    public int? DepartmentId { get; set; }
    public EmployeeStatus? Status { get; set; }
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; }

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    /// <summary>Clamped so a caller cannot ask for an unbounded page and exhaust the server.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => 1,
            > MaxPageSize => MaxPageSize,
            _ => value
        };
    }
}
