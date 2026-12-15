namespace EmployeeManagement.Domain.Entities;

/// <summary>Base type for all persisted entities. Keeps audit columns in one place.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
