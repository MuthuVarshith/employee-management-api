using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Interfaces;

public interface IDepartmentRepository : IRepository<Department>
{
    Task<Department?> GetWithEmployeesAsync(int id, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<(Department Department, int EmployeeCount)>> ListWithCountsAsync(CancellationToken ct = default);
}
