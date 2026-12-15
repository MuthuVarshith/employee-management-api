using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Infrastructure.Persistence.Repositories;

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(AppDbContext context) : base(context) { }

    public async Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken ct = default)
        => await Set.Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<bool> EmailExistsAsync(string email, int? excludingId = null, CancellationToken ct = default)
        => await Set.AnyAsync(e => e.Email == email && (excludingId == null || e.Id != excludingId), ct);

    /// <summary>
    /// Search, filter, sort and page in one query. Every clause is composed onto IQueryable
    /// before it is executed, so the database does the work and only one page crosses the wire.
    /// </summary>
    public async Task<PagedResult<Employee>> SearchAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        var employees = Set.AsNoTracking().Include(e => e.Department).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            employees = employees.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term) ||
                e.JobTitle.ToLower().Contains(term));
        }

        if (query.DepartmentId is int departmentId)
            employees = employees.Where(e => e.DepartmentId == departmentId);

        if (query.Status is { } status)
            employees = employees.Where(e => e.Status == status);

        employees = (query.SortBy?.ToLowerInvariant()) switch
        {
            "salary" => query.SortDescending ? employees.OrderByDescending(e => e.Salary) : employees.OrderBy(e => e.Salary),
            "hiredate" => query.SortDescending ? employees.OrderByDescending(e => e.HireDate) : employees.OrderBy(e => e.HireDate),
            "email" => query.SortDescending ? employees.OrderByDescending(e => e.Email) : employees.OrderBy(e => e.Email),
            _ => query.SortDescending
                ? employees.OrderByDescending(e => e.LastName).ThenByDescending(e => e.FirstName)
                : employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
        };

        // Count before paging, so TotalCount reflects the filter rather than the page.
        var total = await employees.CountAsync(ct);

        var items = await employees
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<Employee>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }
}
