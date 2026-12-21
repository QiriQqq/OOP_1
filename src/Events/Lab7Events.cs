public sealed class EmployeeChangedEventArgs : EventArgs
{
    public int EmployeeId { get; }
    public string EmployeeName { get; }
    public string ChangeType { get; }
    public double PreviousValue { get; }
    public double NewValue { get; }
    public DateTime ChangedAt { get; }
    public EmployeeChangedEventArgs(int employeeId, string employeeName, string changeType, double previousValue, double newValue, DateTime changedAt)
    {
        EmployeeId = employeeId; EmployeeName = employeeName; ChangeType = changeType;
        PreviousValue = previousValue; NewValue = newValue; ChangedAt = changedAt;
    }
}
public sealed record PayrollRecalculatedEvent(double TotalPayroll, DateTime RecalculatedAt);

public interface IEventBus
{
    void Subscribe<T>(Action<T> handler);
    void Unsubscribe<T>(Action<T> handler);
    void Publish<T>(T value);
}

public sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    public void Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(typeof(T), out var list)) _handlers[typeof(T)] = list = new();
        if (!list.Contains(handler)) list.Add(handler);
    }
    public void Unsubscribe<T>(Action<T> handler)
    {
        if (_handlers.TryGetValue(typeof(T), out var list)) list.Remove(handler);
    }
    public void Publish<T>(T value)
    {
        if (!_handlers.TryGetValue(typeof(T), out var list)) return;
        foreach (var handler in list.ToArray())
            try { ((Action<T>)handler)(value); } catch { }
    }
}

public sealed class OrderJournalSubscriber
{
    private readonly List<EmployeeChangedEventArgs> _entries = new();
    public IReadOnlyList<EmployeeChangedEventArgs> Entries => _entries.AsReadOnly();
    public void Handle(object? sender, EmployeeChangedEventArgs e) => _entries.Add(e);
}

public sealed class PayrollRecalculationSubscriber
{
    private readonly Department _department;
    private readonly IEventBus _bus;
    public double LastPayroll { get; private set; }
    public PayrollRecalculationSubscriber(Department department, IEventBus bus)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
        _bus = bus ?? throw new ArgumentNullException(nameof(bus));
    }
    public void Handle(object? sender, EmployeeChangedEventArgs e)
    {
        LastPayroll = _department.TotalPayroll();
        _bus.Publish(new PayrollRecalculatedEvent(LastPayroll, DateTime.UtcNow));
    }
}

public sealed class AccountingNotificationSubscriber : IDisposable
{
    private readonly IEventBus _bus;
    private readonly List<PayrollRecalculatedEvent> _notifications = new();
    public IReadOnlyList<PayrollRecalculatedEvent> Notifications => _notifications.AsReadOnly();
    public AccountingNotificationSubscriber(IEventBus bus)
    {
        _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        _bus.Subscribe<PayrollRecalculatedEvent>(Handle);
    }
    private void Handle(PayrollRecalculatedEvent e) => _notifications.Add(e);
    public void Dispose() => _bus.Unsubscribe<PayrollRecalculatedEvent>(Handle);
}

public sealed record EmployeeReportRow(int EmployeeId, string FullName, string Position, string Grade, double Payment);

public sealed class DepartmentReport : IDisposable
{
    private readonly Department _department;
    private IReadOnlyList<EmployeeReportRow> _rows = Array.Empty<EmployeeReportRow>();
    public IReadOnlyList<EmployeeReportRow> Rows => _rows;
    public int RefreshCount { get; private set; }
    public DepartmentReport(Department department)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
        _department.EmployeeChanged += HandleChange;
        Refresh();
    }
    private void HandleChange(object? sender, EmployeeChangedEventArgs e) => Refresh();
    public void Refresh()
    {
        _rows = _department.Select(e => new EmployeeReportRow(e.Id, e.FullName, e.Position.Title, e.Grade.Name, _department.PaymentFor(e))).ToArray();
        RefreshCount++;
    }
    public void Dispose() => _department.EmployeeChanged -= HandleChange;
}