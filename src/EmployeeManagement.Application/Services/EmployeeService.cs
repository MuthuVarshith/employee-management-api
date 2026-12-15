using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Enums;
using EmployeeManagement.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace EmployeeManagement.Application.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly IUnitOfWork _uow;
    private readonly IEmployeeNotifier _notifier;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        IUnitOfWork uow,
        IEmployeeNotifier notifier,
        ILogger<EmployeeService> logger)
    {
        _employees = employees;
        _departments = departments;
        _uow = uow;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _employees.EmailExistsAsync(email, null, ct))
            throw new ConflictException($"An employee with email '{email}' already exists.");

        var department = await _departments.GetByIdAsync(request.DepartmentId, ct)
            ?? throw new NotFoundException("Department", request.DepartmentId);

        if (request.HireDate.Date > DateTime.UtcNow.Date)
            throw new BusinessRuleException("Hire date cannot be in the future.");

        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber?.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Salary = request.Salary,
            HireDate = request.HireDate.Date,
            DepartmentId = department.Id,
            Status = EmployeeStatus.Active
        };

        await _employees.AddAsync(employee, ct);
        await _uow.SaveChangesAsync(ct);

        employee.Department = department;
        _notifier.RaiseCreated(this, employee);
        _logger.LogInformation("Employee {EmployeeId} created in department {DepartmentId}", employee.Id, department.Id);

        return employee.ToResponse();
    }

    public async Task<EmployeeResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var employee = await _employees.GetWithDepartmentAsync(id, ct)
            ?? throw new NotFoundException("Employee", id);
        return employee.ToResponse();
    }

    public async Task<PagedResult<EmployeeResponse>> SearchAsync(EmployeeQuery query, CancellationToken ct = default)
    {
        var page = await _employees.SearchAsync(query, ct);
        return new PagedResult<EmployeeResponse>
        {
            Items = page.Items.Select(e => e.ToResponse()).ToList(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };
    }

    public async Task<EmployeeResponse> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct = default)
    {
        var employee = await _employees.GetWithDepartmentAsync(id, ct)
            ?? throw new NotFoundException("Employee", id);

        if (employee.DepartmentId != request.DepartmentId)
        {
            var department = await _departments.GetByIdAsync(request.DepartmentId, ct)
                ?? throw new NotFoundException("Department", request.DepartmentId);
            employee.Department = department;
            employee.DepartmentId = department.Id;
        }

        var wasTerminated = employee.Status == EmployeeStatus.Terminated;

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.PhoneNumber = request.PhoneNumber?.Trim();
        employee.JobTitle = request.JobTitle.Trim();
        employee.Salary = request.Salary;
        employee.Status = request.Status;
        employee.UpdatedAtUtc = DateTime.UtcNow;

        _employees.Update(employee);
        await _uow.SaveChangesAsync(ct);

        if (!wasTerminated && employee.Status == EmployeeStatus.Terminated)
            _notifier.RaiseTerminated(this, employee);

        return employee.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Employee", id);

        _employees.Remove(employee);
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Employee {EmployeeId} deleted", id);
    }
}
