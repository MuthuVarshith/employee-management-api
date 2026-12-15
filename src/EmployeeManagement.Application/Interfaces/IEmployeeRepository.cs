using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken ct = default);
    Task<PagedResult<Employee>> SearchAsync(EmployeeQuery query, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? excludingId = null, CancellationToken ct = default);
}
