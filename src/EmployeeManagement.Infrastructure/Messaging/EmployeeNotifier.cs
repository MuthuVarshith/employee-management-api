using EmployeeManagement.Application.Common;
using EmployeeManagement.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace EmployeeManagement.Infrastructure.Messaging;

/// <summary>
/// Concrete event publisher. Today the only subscriber writes to the log; an email sender or
/// a queue producer can subscribe later without the service layer changing at all.
/// </summary>
public class EmployeeNotifier : IEmployeeNotifier
{
    private readonly ILogger<EmployeeNotifier> _logger;

    public EmployeeNotifier(ILogger<EmployeeNotifier> logger)
    {
        _logger = logger;
        EmployeeCreated += (_, e) => _logger.LogInformation("Event: employee {Name} created", e.Employee.FullName);
        EmployeeTerminated += (_, e) => _logger.LogWarning("Event: employee {Name} terminated", e.Employee.FullName);
    }

    public event EmployeeChangedHandler? EmployeeCreated;
    public event EmployeeChangedHandler? EmployeeTerminated;

    public void RaiseCreated(object sender, Employee employee)
        => EmployeeCreated?.Invoke(sender, new EmployeeEventArgs(employee));

    public void RaiseTerminated(object sender, Employee employee)
        => EmployeeTerminated?.Invoke(sender, new EmployeeEventArgs(employee));
}
