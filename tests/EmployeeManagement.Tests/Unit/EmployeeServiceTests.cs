using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Application.Services;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Enums;
using EmployeeManagement.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EmployeeManagement.Tests.Unit;

/// <summary>
/// Service-level unit tests. Every dependency is mocked, so a failure here is a defect in the
/// business rules rather than in EF Core or the database.
/// </summary>
public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IDepartmentRepository> _departments = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IEmployeeNotifier> _notifier = new();
    private readonly EmployeeService _sut;

    public EmployeeServiceTests()
    {
        _sut = new EmployeeService(
            _employees.Object,
            _departments.Object,
            _uow.Object,
            _notifier.Object,
            NullLogger<EmployeeService>.Instance);
    }

    private static CreateEmployeeRequest ValidRequest() => new()
    {
        FirstName = "Asha",
        LastName = "Rao",
        Email = "Asha.Rao@Example.com",
        JobTitle = "Software Engineer",
        Salary = 850000m,
        HireDate = DateTime.UtcNow.AddDays(-30),
        DepartmentId = 1
    };

    // ---------- positive cases ----------

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsAndReturnsEmployee()
    {
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                  .ReturnsAsync(false);
        _departments.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG" });

        var result = await _sut.CreateAsync(ValidRequest());

        result.FullName.Should().Be("Asha Rao");
        result.DepartmentName.Should().Be("Engineering");
        result.Status.Should().Be(nameof(EmployeeStatus.Active));
        _employees.Verify(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NormalisesEmailToLowerCase()
    {
        Employee? captured = null;
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _employees.Setup(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
                  .Callback<Employee, CancellationToken>((e, _) => captured = e);
        _departments.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG" });

        await _sut.CreateAsync(ValidRequest());

        captured!.Email.Should().Be("asha.rao@example.com");
    }

    [Fact]
    public async Task CreateAsync_RaisesEmployeeCreatedEvent()
    {
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _departments.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG" });

        await _sut.CreateAsync(ValidRequest());

        _notifier.Verify(n => n.RaiseCreated(It.IsAny<object>(), It.IsAny<Employee>()), Times.Once);
    }

    // ---------- negative cases ----------

    [Fact]
    public async Task CreateAsync_WithDuplicateEmail_ThrowsConflict()
    {
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
                  .ReturnsAsync(true);

        var act = () => _sut.CreateAsync(ValidRequest());

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*already exists*");
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithUnknownDepartment_ThrowsNotFound()
    {
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _departments.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((Department?)null);

        var act = () => _sut.CreateAsync(ValidRequest());

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFound()
    {
        _employees.Setup(r => r.GetWithDepartmentAsync(99, It.IsAny<CancellationToken>()))
                  .ReturnsAsync((Employee?)null);

        var act = () => _sut.GetByIdAsync(99);

        await act.Should().ThrowAsync<NotFoundException>().WithMessage("*99*");
    }

    // ---------- boundary values ----------

    [Theory]
    [InlineData(1)]      // the first day that must be rejected
    [InlineData(30)]
    public async Task CreateAsync_WithFutureHireDate_ThrowsBusinessRule(int daysAhead)
    {
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _departments.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG" });

        var request = ValidRequest();
        request.HireDate = DateTime.UtcNow.AddDays(daysAhead);

        var act = () => _sut.CreateAsync(request);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*future*");
    }

    [Fact]
    public async Task CreateAsync_WithTodayAsHireDate_IsAccepted()
    {
        // Boundary: today is the last valid value, tomorrow is the first invalid one.
        _employees.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _departments.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG" });

        var request = ValidRequest();
        request.HireDate = DateTime.UtcNow;

        var result = await _sut.CreateAsync(request);

        result.Should().NotBeNull();
    }

    // ---------- status transitions ----------

    [Fact]
    public async Task UpdateAsync_WhenStatusBecomesTerminated_RaisesTerminatedEventOnce()
    {
        var employee = new Employee
        {
            Id = 5, FirstName = "Asha", LastName = "Rao", Email = "asha@example.com",
            JobTitle = "Engineer", DepartmentId = 1, Status = EmployeeStatus.Active,
            Department = new Department { Id = 1, Name = "Engineering", Code = "ENG" }
        };
        _employees.Setup(r => r.GetWithDepartmentAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        await _sut.UpdateAsync(5, new UpdateEmployeeRequest
        {
            FirstName = "Asha", LastName = "Rao", JobTitle = "Engineer",
            Salary = 900000m, Status = EmployeeStatus.Terminated, DepartmentId = 1
        });

        _notifier.Verify(n => n.RaiseTerminated(It.IsAny<object>(), employee), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenAlreadyTerminated_DoesNotRaiseEventAgain()
    {
        var employee = new Employee
        {
            Id = 6, FirstName = "Ravi", LastName = "Kumar", Email = "ravi@example.com",
            JobTitle = "Analyst", DepartmentId = 1, Status = EmployeeStatus.Terminated,
            Department = new Department { Id = 1, Name = "Engineering", Code = "ENG" }
        };
        _employees.Setup(r => r.GetWithDepartmentAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        await _sut.UpdateAsync(6, new UpdateEmployeeRequest
        {
            FirstName = "Ravi", LastName = "Kumar", JobTitle = "Analyst",
            Salary = 700000m, Status = EmployeeStatus.Terminated, DepartmentId = 1
        });

        _notifier.Verify(n => n.RaiseTerminated(It.IsAny<object>(), It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task SearchAsync_MapsPagingMetadataThrough()
    {
        _employees.Setup(r => r.SearchAsync(It.IsAny<EmployeeQuery>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new PagedResult<Employee>
                  {
                      Items = new List<Employee>
                      {
                          new() { Id = 1, FirstName = "A", LastName = "B", Email = "a@b.com", JobTitle = "Dev" }
                      },
                      Page = 2, PageSize = 10, TotalCount = 35
                  });

        var result = await _sut.SearchAsync(new EmployeeQuery { Page = 2, PageSize = 10 });

        result.TotalPages.Should().Be(4);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeTrue();
    }
}
