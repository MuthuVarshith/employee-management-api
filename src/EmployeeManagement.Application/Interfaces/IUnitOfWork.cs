namespace EmployeeManagement.Application.Interfaces;

/// <summary>
/// One transactional boundary per request. Services call SaveChangesAsync once, so a
/// multi-step operation either lands completely or not at all.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
