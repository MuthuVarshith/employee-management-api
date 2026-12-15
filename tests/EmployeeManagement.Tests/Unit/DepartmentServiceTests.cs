using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Application.Services;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace EmployeeManagement.Tests.Unit;

public class DepartmentServiceTests
{
    private readonly Mock<IDepartmentRepository> _departments = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly DepartmentService _sut;

    public DepartmentServiceTests() => _sut = new DepartmentService(_departments.Object, _uow.Object);

    [Fact]
    public async Task CreateAsync_UpperCasesTheCode()
    {
        Department? captured = null;
        _departments.Setup(r => r.CodeExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _departments.Setup(r => r.AddAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>()))
                    .Callback<Department, CancellationToken>((d, _) => captured = d);

        await _sut.CreateAsync(new CreateDepartmentRequest { Name = "Finance", Code = "fin" });

        captured!.Code.Should().Be("FIN");
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateCode_ThrowsConflict()
    {
        _departments.Setup(r => r.CodeExistsAsync("ENG", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => _sut.CreateAsync(new CreateDepartmentRequest { Name = "Engineering", Code = "ENG" });

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task DeleteAsync_WithEmployeesStillAssigned_IsRefused()
    {
        // The important rule: deleting a department must never cascade into deleting people.
        var department = new Department
        {
            Id = 1, Name = "Engineering", Code = "ENG",
            Employees = new List<Employee> { new() { Id = 1, FirstName = "A", LastName = "B" } }
        };
        _departments.Setup(r => r.GetWithEmployeesAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(department);

        var act = () => _sut.DeleteAsync(1);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*cannot be deleted*");
        _departments.Verify(r => r.Remove(It.IsAny<Department>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenEmpty_RemovesTheDepartment()
    {
        var department = new Department { Id = 2, Name = "Legal", Code = "LEG" };
        _departments.Setup(r => r.GetWithEmployeesAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(department);

        await _sut.DeleteAsync(2);

        _departments.Verify(r => r.Remove(department), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFound()
    {
        _departments.Setup(r => r.GetWithEmployeesAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync((Department?)null);

        await FluentActions.Awaiting(() => _sut.GetByIdAsync(42)).Should().ThrowAsync<NotFoundException>();
    }
}
