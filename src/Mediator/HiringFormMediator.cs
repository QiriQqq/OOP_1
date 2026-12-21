public sealed record SalaryRange(double Minimum, double Maximum)
{
    public bool Contains(double value) => value >= Minimum && value <= Maximum;
}
public sealed record HiringFormData(string Position, double Salary, int HoursPerWeek);

public sealed class HiringPositionField
{
    private HiringFormMediator? _mediator;
    public string Value { get; private set; } = "";
    internal void Attach(HiringFormMediator mediator) => _mediator = mediator;
    public void Change(string value) { Value = value; _mediator?.OnChanged(); }
}
public sealed class HiringSalaryField
{
    private HiringFormMediator? _mediator;
    public double Value { get; private set; }
    internal void Attach(HiringFormMediator mediator) => _mediator = mediator;
    public void Change(double value) { Value = value; _mediator?.OnChanged(); }
}
public sealed class HiringScheduleField
{
    private HiringFormMediator? _mediator;
    public int HoursPerWeek { get; private set; } = 40;
    internal void Attach(HiringFormMediator mediator) => _mediator = mediator;
    public void Change(int value) { HoursPerWeek = value; _mediator?.OnChanged(); }
}
public sealed class HiringSubmitButton
{
    private HiringFormMediator? _mediator;
    public bool IsEnabled { get; internal set; }
    internal void Attach(HiringFormMediator mediator) => _mediator = mediator;
    public bool Click() => IsEnabled && (_mediator?.Submit() ?? false);
}
public sealed class HiringFormMediator
{
    private readonly Department _department;
    private readonly IReadOnlyDictionary<string, SalaryRange> _ranges;
    private readonly Func<HiringFormData, SalariedEmployee> _factory;
    public HiringPositionField PositionField { get; } = new();
    public HiringSalaryField SalaryField { get; } = new();
    public HiringScheduleField ScheduleField { get; } = new();
    public HiringSubmitButton SubmitButton { get; } = new();
    public HiringFormMediator(Department department, IReadOnlyDictionary<string, SalaryRange> ranges, Func<HiringFormData, SalariedEmployee> factory)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
        _ranges = ranges ?? throw new ArgumentNullException(nameof(ranges));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        PositionField.Attach(this); SalaryField.Attach(this); ScheduleField.Attach(this); SubmitButton.Attach(this);
        OnChanged();
    }
    internal void OnChanged()
    {
        SalaryRange? range = null;
        bool positionValid = !string.IsNullOrWhiteSpace(PositionField.Value) && _ranges.TryGetValue(PositionField.Value, out range);
        bool salaryValid = positionValid && range!.Contains(SalaryField.Value);
        SubmitButton.IsEnabled = salaryValid && ScheduleField.HoursPerWeek is >= 1 and <= 60 && _department.HasFreeSeat;
    }
    internal bool Submit()
    {
        OnChanged();
        if (!SubmitButton.IsEnabled) return false;
        var employee = _factory(new HiringFormData(PositionField.Value, SalaryField.Value, ScheduleField.HoursPerWeek));
        employee.Hire();
        _department.Hire(employee);
        OnChanged();
        return true;
    }
}