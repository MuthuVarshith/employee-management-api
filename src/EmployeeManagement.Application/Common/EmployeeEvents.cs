using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Common;

/// <summary>Payload for employee lifecycle notifications.</summary>
public class EmployeeEventArgs : EventArgs
{
    public EmployeeEventArgs(Employee employee) => Employee = employee;
    public Employee Employee { get; }
}

/// <summary>
/// Delegate + event pair used by the service layer to announce lifecycle changes without
/// taking a dependency on whoever reacts to them (logging today, email or a queue later).
/// </summary>
public delegate void EmployeeChangedHandler(object sender, EmployeeEventArgs e);

public interface IEmployeeNotifier
{
    event EmployeeChangedHandler? EmployeeCreated;
    event EmployeeChangedHandler? EmployeeTerminated;
    void RaiseCreated(object sender, Employee employee);
    void RaiseTerminated(object sender, Employee employee);
}
