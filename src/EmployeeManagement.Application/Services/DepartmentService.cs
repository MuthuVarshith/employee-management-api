using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Exceptions;

namespace EmployeeManagement.Application.Services;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departments;
    private readonly IUnitOfWork _uow;

    public DepartmentService(IDepartmentRepository departments, IUnitOfWork uow)
    {
        _departments = departments;
        _uow = uow;
    }

    public async Task<DepartmentResponse> CreateAsync(CreateDepartmentRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _departments.CodeExistsAsync(code, ct))
            throw new ConflictException($"Department code '{code}' is already in use.");

        var department = new Department
        {
            Name = request.Name.Trim(),
            Code = code,
            Description = request.Description?.Trim()
        };

        await _departments.AddAsync(department, ct);
        await _uow.SaveChangesAsync(ct);

        return department.ToResponse(0);
    }

    public async Task<IReadOnlyList<DepartmentResponse>> ListAsync(CancellationToken ct = default)
    {
        var rows = await _departments.ListWithCountsAsync(ct);
        return rows.Select(r => r.Department.ToResponse(r.EmployeeCount)).ToList();
    }

    public async Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var department = await _departments.GetWithEmployeesAsync(id, ct)
            ?? throw new NotFoundException("Department", id);
        return department.ToResponse(department.Employees.Count);
    }

    public async Task<DepartmentResponse> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken ct = default)
    {
        var department = await _departments.GetWithEmployeesAsync(id, ct)
            ?? throw new NotFoundException("Department", id);

        department.Name = request.Name.Trim();
        department.Description = request.Description?.Trim();
        department.UpdatedAtUtc = DateTime.UtcNow;

        _departments.Update(department);
        await _uow.SaveChangesAsync(ct);

        return department.ToResponse(department.Employees.Count);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var department = await _departments.GetWithEmployeesAsync(id, ct)
            ?? throw new NotFoundException("Department", id);

        // Refuse rather than cascade: deleting a department must never silently delete people.
        if (department.Employees.Count > 0)
            throw new BusinessRuleException(
                $"Department '{department.Name}' still has {department.Employees.Count} employee(s) and cannot be deleted.");

        _departments.Remove(department);
        await _uow.SaveChangesAsync(ct);
    }
}
