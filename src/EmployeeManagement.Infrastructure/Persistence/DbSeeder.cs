using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Infrastructure.Persistence;

public static class DbSeeder
{
    /// <summary>
    /// Seeds an admin and two departments so a fresh clone is usable immediately.
    /// The seed password comes from configuration; there is no hard-coded credential.
    /// </summary>
    public static async Task SeedAsync(AppDbContext context, IPasswordHasher hasher, string adminEmail, string adminPassword)
    {
        if (!await context.Departments.AnyAsync())
        {
            context.Departments.AddRange(
                new Department { Name = "Engineering", Code = "ENG", Description = "Product engineering" },
                new Department { Name = "Human Resources", Code = "HR", Description = "People operations" });
        }

        if (!await context.Users.AnyAsync(u => u.Email == adminEmail))
        {
            context.Users.Add(new User
            {
                Email = adminEmail,
                DisplayName = "System Administrator",
                PasswordHash = hasher.Hash(adminPassword),
                Role = UserRole.Admin
            });
        }

        await context.SaveChangesAsync();
    }
}
