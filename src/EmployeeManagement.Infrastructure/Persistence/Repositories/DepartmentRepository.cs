using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Infrastructure.Persistence.Repositories;

public class DepartmentRepository : Repository<Department>, IDepartmentRepository
{
    public DepartmentRepository(AppDbContext context) : base(context) { }

    public async Task<Department?> GetWithEmployeesAsync(int id, CancellationToken ct = default)
        => await Set.Include(d => d.Employees).FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<bool> CodeExistsAsync(string code, CancellationToken ct = default)
        => await Set.AnyAsync(d => d.Code == code, ct);

    /// <summary>Projects the count in SQL instead of loading every employee row to call .Count.</summary>
    public async Task<IReadOnlyList<(Department Department, int EmployeeCount)>> ListWithCountsAsync(CancellationToken ct = default)
    {
        var rows = await Set.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new { Department = d, EmployeeCount = d.Employees.Count })
            .ToListAsync(ct);

        return rows.Select(r => (r.Department, r.EmployeeCount)).ToList();
    }
}
