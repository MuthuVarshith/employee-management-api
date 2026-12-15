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

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _tokens.Setup(t => t.CreateAccessToken(It.IsAny<User>()))
               .Returns(("signed.jwt.token", DateTime.UtcNow.AddHours(1)));

        _sut = new AuthService(_users.Object, _hasher.Object, _tokens.Object, _uow.Object,
                               NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task RegisterAsync_HashesThePasswordBeforeSaving()
    {
        User? captured = null;
        _users.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _users.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
              .Callback<User, CancellationToken>((u, _) => captured = u);
        _hasher.Setup(h => h.Hash("Str0ngPass!")).Returns("hashed-value");

        await _sut.RegisterAsync(new RegisterRequest
        {
            Email = "New.User@Example.com", Password = "Str0ngPass!", DisplayName = "New User", Role = UserRole.Manager
        });

        captured!.PasswordHash.Should().Be("hashed-value");
        captured.PasswordHash.Should().NotContain("Str0ngPass!");
        captured.Email.Should().Be("new.user@example.com");
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsConflict()
    {
        _users.Setup(r => r.GetByEmailAsync("taken@example.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = 1, Email = "taken@example.com" });

        var act = () => _sut.RegisterAsync(new RegisterRequest
        {
            Email = "taken@example.com", Password = "Str0ngPass!", DisplayName = "Dup"
        });

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task LoginAsync_WithCorrectCredentials_ReturnsToken()
    {
        _users.Setup(r => r.GetByEmailAsync("a@b.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = 1, Email = "a@b.com", PasswordHash = "h", Role = UserRole.Admin, IsActive = true });
        _hasher.Setup(h => h.Verify("correct", "h")).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest { Email = "a@b.com", Password = "correct" });

        result.AccessToken.Should().Be("signed.jwt.token");
        result.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsAuthentication()
    {
        _users.Setup(r => r.GetByEmailAsync("a@b.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = 1, Email = "a@b.com", PasswordHash = "h", IsActive = true });
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        var act = () => _sut.LoginAsync(new LoginRequest { Email = "a@b.com", Password = "wrong" });

        await act.Should().ThrowAsync<AuthenticationException>().WithMessage("Invalid email or password.");
    }

    [Fact]
    public async Task LoginAsync_ForUnknownEmail_GivesTheSameMessageAsAWrongPassword()
    {
        // Enumeration guard: the response must not reveal whether the account exists.
        _users.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var act = () => _sut.LoginAsync(new LoginRequest { Email = "nobody@example.com", Password = "whatever" });

        await act.Should().ThrowAsync<AuthenticationException>().WithMessage("Invalid email or password.");
    }

    [Fact]
    public async Task LoginAsync_ForDeactivatedAccount_IsRejected()
    {
        _users.Setup(r => r.GetByEmailAsync("a@b.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = 1, Email = "a@b.com", PasswordHash = "h", IsActive = false });
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        var act = () => _sut.LoginAsync(new LoginRequest { Email = "a@b.com", Password = "correct" });

        await act.Should().ThrowAsync<AuthenticationException>().WithMessage("*deactivated*");
    }
}
