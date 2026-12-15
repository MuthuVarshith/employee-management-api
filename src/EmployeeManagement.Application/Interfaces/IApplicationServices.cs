using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;

namespace EmployeeManagement.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public interface IEmployeeService
{
    Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken ct = default);
    Task<EmployeeResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResult<EmployeeResponse>> SearchAsync(EmployeeQuery query, CancellationToken ct = default);
    Task<EmployeeResponse> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IDepartmentService
{
    Task<DepartmentResponse> CreateAsync(CreateDepartmentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentResponse>> ListAsync(CancellationToken ct = default);
    Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<DepartmentResponse> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
