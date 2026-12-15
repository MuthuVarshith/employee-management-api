using EmployeeManagement.Infrastructure.Security;
using FluentAssertions;

namespace EmployeeManagement.Tests.Unit;

public class PasswordHasherTests
{
    private readonly PasswordHasher _sut = new();

    [Fact]
    public void Hash_ThenVerify_ReturnsTrueForTheSamePassword()
    {
        var hash = _sut.Hash("Str0ngPass!");

        _sut.Verify("Str0ngPass!", hash).Should().BeTrue();
    }

    [Fact]
    public void Hash_ProducesADifferentHashEachTime()
    {
        // BCrypt salts every call, so identical passwords must not produce identical hashes.
        _sut.Hash("Str0ngPass!").Should().NotBe(_sut.Hash("Str0ngPass!"));
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
        => _sut.Verify("wrong", _sut.Hash("Str0ngPass!")).Should().BeFalse();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_WithEmptyPassword_Throws(string password)
        => FluentActions.Invoking(() => _sut.Hash(password)).Should().Throw<ArgumentException>();

    [Fact]
    public void Verify_WithMalformedStoredHash_FailsClosed()
        => _sut.Verify("anything", "not-a-bcrypt-hash").Should().BeFalse();
}
