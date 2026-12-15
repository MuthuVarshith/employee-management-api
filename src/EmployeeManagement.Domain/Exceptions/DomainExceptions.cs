namespace EmployeeManagement.Domain.Exceptions;

/// <summary>Base for errors the API can translate into a meaningful HTTP status.</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

/// <summary>The requested resource does not exist. Maps to 404.</summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string resource, object key)
        : base($"{resource} with identifier '{key}' was not found.") { }
}

/// <summary>The request breaks a uniqueness or state rule. Maps to 409.</summary>
public class ConflictException : DomainException
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>The request is syntactically valid but breaks a business rule. Maps to 400.</summary>
public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message) { }
}

/// <summary>Credentials rejected. Maps to 401.</summary>
public class AuthenticationException : DomainException
{
    public AuthenticationException(string message) : base(message) { }
}
