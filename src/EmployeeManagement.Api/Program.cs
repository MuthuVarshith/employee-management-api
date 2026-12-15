using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using EmployeeManagement.Api.Middleware;
using EmployeeManagement.Application.Interfaces;
using EmployeeManagement.Infrastructure;
using EmployeeManagement.Infrastructure.Persistence;
using EmployeeManagement.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Accept and emit enums as names ("Admin", "OnLeave"), not just the underlying integers.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddInfrastructure(builder.Configuration);

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

// No signing key is committed to source control. In Development one is generated per run so a
// fresh clone starts with `dotnet run`; tokens stop working when the process restarts, which is
// correct for a throwaway key. Outside Development a missing key is a deployment mistake and the
// process refuses to start, rather than failing with a 500 on the first login.
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Jwt:SigningKey is missing or shorter than 32 characters. Set it via user-secrets " +
            "(dotnet user-secrets set \"Jwt:SigningKey\" \"<32+ char value>\") or the " +
            "Jwt__SigningKey environment variable before starting the API.");
    }

    jwt.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    builder.Configuration["Jwt:SigningKey"] = jwt.SigningKey;
    Console.WriteLine("[dev] No Jwt:SigningKey configured - generated an ephemeral one for this run.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            // Default is five minutes of grace; expiry should mean expiry.
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Employee Management API",
        Version = "v1",
        Description = "ASP.NET Core Web API for employee and department management with JWT authentication and role-based access control."
    });

    // Lets Swagger UI send the bearer token, so the protected routes are testable from the browser.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the token returned by /api/auth/login."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Must run first so it can catch anything thrown further down the pipeline.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.DocumentTitle = "Employee Management API");
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", utc = DateTime.UtcNow }))
   .WithTags("Health")
   .AllowAnonymous();

// Apply migrations and seed on start-up so a fresh clone runs with one command.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();

    var seed = app.Configuration.GetSection("Seed");
    var adminEmail = seed.GetValue<string>("AdminEmail");
    var adminPassword = seed.GetValue<string>("AdminPassword");

    // No seed password is committed either. In Development one is generated and printed once,
    // so a fresh clone has a usable admin without a credential living in the repository.
    if (string.IsNullOrWhiteSpace(adminPassword) && app.Environment.IsDevelopment())
    {
        adminEmail = string.IsNullOrWhiteSpace(adminEmail) ? "admin@employeemanagement.local" : adminEmail;
        adminPassword = $"Dev-{Convert.ToBase64String(RandomNumberGenerator.GetBytes(12))}!";
        Console.WriteLine($"[dev] Seeded admin: {adminEmail} / {adminPassword}");
        Console.WriteLine("[dev] Generated for this run only. Set Seed:AdminPassword in user-secrets to keep one.");
    }

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await DbSeeder.SeedAsync(context, hasher, adminEmail, adminPassword);
    }
}

app.Run();

/// <summary>Exposed so the integration test project can host the API in-memory.</summary>
public partial class Program { }

