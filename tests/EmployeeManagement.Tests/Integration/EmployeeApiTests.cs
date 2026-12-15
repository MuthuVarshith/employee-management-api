using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EmployeeManagement.Application.Common;
using EmployeeManagement.Application.DTOs;
using EmployeeManagement.Domain.Enums;
using FluentAssertions;

namespace EmployeeManagement.Tests.Integration;

/// <summary>
/// End-to-end API tests: HTTP request in, HTTP status and JSON out, through the real pipeline
/// including authentication, model validation, the service layer and the database.
/// </summary>
public class EmployeeApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public EmployeeApiTests(ApiFactory factory) => _factory = factory;

    private async Task<HttpClient> AuthenticatedClientAsync(UserRole role = UserRole.Admin)
    {
        var client = _factory.CreateClient();
        var email = $"{role}.{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = "Str0ngPass!", DisplayName = $"{role} User", Role = role
        });
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    private static async Task<int> CreateDepartmentAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/departments", new CreateDepartmentRequest
        {
            Name = $"Dept {Guid.NewGuid():N}"[..20],
            Code = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<DepartmentResponse>();
        return created!.Id;
    }

    private static CreateEmployeeRequest NewEmployee(int departmentId) => new()
    {
        FirstName = "Asha",
        LastName = "Rao",
        Email = $"asha.{Guid.NewGuid():N}@example.com",
        JobTitle = "Software Engineer",
        Salary = 850000m,
        HireDate = DateTime.UtcNow.AddDays(-10),
        DepartmentId = departmentId
    };

    // ---------- health and auth ----------

    [Fact]
    public async Task Health_IsAnonymousAndReturns200()
    {
        var response = await _factory.CreateClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Employees_WithoutToken_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync("/api/employees");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401AndProblemJson()
    {
        var client = _factory.CreateClient();
        var email = $"login.{Guid.NewGuid():N}@example.com";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = "Str0ngPass!", DisplayName = "Login Test"
        });

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email, Password = "WrongPass!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    // ---------- CRUD ----------

    [Fact]
    public async Task CreateEmployee_Returns201AndIsRetrievable()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);

        var create = await client.PostAsJsonAsync("/api/employees", NewEmployee(departmentId));
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        created!.FullName.Should().Be("Asha Rao");

        var fetched = await client.GetFromJsonAsync<EmployeeResponse>($"/api/employees/{created.Id}");
        fetched!.Email.Should().Be(created.Email);
    }

    [Fact]
    public async Task GetEmployee_ThatDoesNotExist_Returns404()
    {
        var client = await AuthenticatedClientAsync();

        var response = await client.GetAsync("/api/employees/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateEmployee_WithInvalidEmail_Returns400()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);
        var request = NewEmployee(departmentId);
        request.Email = "not-an-email";

        var response = await client.PostAsJsonAsync("/api/employees", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateEmployee_WithDuplicateEmail_Returns409()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);
        var request = NewEmployee(departmentId);

        (await client.PostAsJsonAsync("/api/employees", request)).StatusCode.Should().Be(HttpStatusCode.Created);
        var duplicate = await client.PostAsJsonAsync("/api/employees", request);

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UpdateEmployee_ChangesTheStoredValues()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);
        var created = await (await client.PostAsJsonAsync("/api/employees", NewEmployee(departmentId)))
            .Content.ReadFromJsonAsync<EmployeeResponse>();

        var update = await client.PutAsJsonAsync($"/api/employees/{created!.Id}", new UpdateEmployeeRequest
        {
            FirstName = "Asha", LastName = "Rao-Menon", JobTitle = "Senior Engineer",
            Salary = 1_200_000m, Status = EmployeeStatus.OnLeave, DepartmentId = departmentId
        });

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await update.Content.ReadFromJsonAsync<EmployeeResponse>();
        updated!.FullName.Should().Be("Asha Rao-Menon");
        updated.Status.Should().Be(nameof(EmployeeStatus.OnLeave));
        updated.Salary.Should().Be(1_200_000m);
    }

    [Fact]
    public async Task DeleteEmployee_Returns204AndThen404()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);
        var created = await (await client.PostAsJsonAsync("/api/employees", NewEmployee(departmentId)))
            .Content.ReadFromJsonAsync<EmployeeResponse>();

        (await client.DeleteAsync($"/api/employees/{created!.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/employees/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ---------- role-based access control ----------

    [Fact]
    public async Task CreateEmployee_AsViewer_Returns403()
    {
        var client = await AuthenticatedClientAsync(UserRole.Viewer);
        var adminClient = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(adminClient);

        var response = await client.PostAsJsonAsync("/api/employees", NewEmployee(departmentId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteEmployee_AsManager_Returns403()
    {
        // Managers may create and update, but deletion is Admin-only.
        var adminClient = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(adminClient);
        var created = await (await adminClient.PostAsJsonAsync("/api/employees", NewEmployee(departmentId)))
            .Content.ReadFromJsonAsync<EmployeeResponse>();

        var managerClient = await AuthenticatedClientAsync(UserRole.Manager);
        var response = await managerClient.DeleteAsync($"/api/employees/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ---------- search, filter, pagination ----------

    [Fact]
    public async Task Search_ByTerm_ReturnsOnlyMatchingEmployees()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);

        var unique = Guid.NewGuid().ToString("N")[..8];
        var request = NewEmployee(departmentId);
        request.LastName = unique;
        await client.PostAsJsonAsync("/api/employees", request);

        var page = await client.GetFromJsonAsync<PagedResult<EmployeeResponse>>($"/api/employees?search={unique}");

        page!.TotalCount.Should().Be(1);
        page.Items.Single().LastName.Should().Be(unique);
    }

    [Fact]
    public async Task Search_WithPageSizeAboveTheCap_IsClampedTo100()
    {
        var client = await AuthenticatedClientAsync();

        var page = await client.GetFromJsonAsync<PagedResult<EmployeeResponse>>("/api/employees?pageSize=5000");

        page!.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task Search_WithPageBelowOne_IsClampedToOne()
    {
        var client = await AuthenticatedClientAsync();

        var page = await client.GetFromJsonAsync<PagedResult<EmployeeResponse>>("/api/employees?page=0");

        page!.Page.Should().Be(1);
    }

    // ---------- department rules ----------

    [Fact]
    public async Task DeleteDepartment_WithEmployees_Returns400()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);
        await client.PostAsJsonAsync("/api/employees", NewEmployee(departmentId));

        var response = await client.DeleteAsync($"/api/departments/{departmentId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteDepartment_WhenEmpty_Returns204()
    {
        var client = await AuthenticatedClientAsync();
        var departmentId = await CreateDepartmentAsync(client);

        var response = await client.DeleteAsync($"/api/departments/{departmentId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
