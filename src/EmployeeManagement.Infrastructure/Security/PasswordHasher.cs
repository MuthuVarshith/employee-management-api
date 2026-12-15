using EmployeeManagement.Application.Interfaces;

namespace EmployeeManagement.Infrastructure.Security;

/// <summary>
/// BCrypt with a work factor of 12. A plain SHA hash would be far too fast to brute-force
/// against; BCrypt is deliberately slow and salts every hash.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password must not be empty.", nameof(password));

        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // A malformed stored hash must fail closed, not crash the login endpoint.
            return false;
        }
    }
}
