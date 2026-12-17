public interface IHrCommand
{
    void Execute();
    void Undo();
}

public sealed class HireCommand : IHrCommand
{
    private readonly Department _department;
    private readonly Employee _employee;
    private EmployeeState? _previousState;

    public HireCommand(Department department, Employee employee)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
        _employee = employee ?? throw new ArgumentNullException(nameof(employee));
    }

    public void Execute()
    {
        if (_previousState != null)
            throw new InvalidOperationException("Команда приёма уже выполнена");

        _department.EnsureCanAccept(_employee);
        EmployeeState previousState = _employee.State;
        _employee.Hire();
        _department.Hire(_employee);
        _previousState = previousState;
    }

    public void Undo()
    {
        EmployeeState previousState = _previousState
            ?? throw new InvalidOperationException("Команда приёма ещё не выполнялась");

        if (!_department.Fire(_employee.Id))
            throw new InvalidOperationException("Сотрудника уже нет в отделе, приём отменить нельзя");
        _employee.RestoreState(previousState);
        _previousState = null;
    }
}

public sealed class TransferCommand : IHrCommand
{
    private readonly Employee _employee;
    private readonly Department _source;
    private readonly Department _target;
    private int? _previousIndex;

    public TransferCommand(Employee employee, Department source, Department target)
    {
        _employee = employee ?? throw new ArgumentNullException(nameof(employee));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _target = target ?? throw new ArgumentNullException(nameof(target));
    }

    public void Execute()
    {
        if (_previousIndex != null)
            throw new InvalidOperationException("Команда перевода уже выполнена");

        _employee.EnsureEmployed();
        int index = _source.IndexOf(_employee);
        if (index < 0)
            throw new InvalidOperationException("Сотрудник не числится в исходном отделе");
        _target.EnsureCanAccept(_employee);

        _source.Fire(_employee.Id);
        _target.Hire(_employee);
        _previousIndex = index;
    }

    public void Undo()
    {
        int previousIndex = _previousIndex
            ?? throw new InvalidOperationException("Команда перевода ещё не выполнялась");

        if (!_target.Contains(_employee))
            throw new InvalidOperationException("Сотрудника уже нет в новом отделе, перевод отменить нельзя");
        _source.EnsureCanAccept(_employee);

        _target.Fire(_employee.Id);
        _source.Insert(previousIndex, _employee);
        _previousIndex = null;
    }
}

public sealed class RaiseSalaryCommand : IHrCommand
{
    private readonly SalariedEmployee _employee;
    private readonly double _percent;
    private readonly double _maxAmount;
    private double? _previousSalary;

    public RaiseSalaryCommand(SalariedEmployee employee, double percent, double maxAmount = double.MaxValue)
    {
        _employee = employee ?? throw new ArgumentNullException(nameof(employee));
        _percent = percent;
        _maxAmount = maxAmount;
    }

    public void Execute()
    {
        if (_previousSalary != null)
            throw new InvalidOperationException("Команда повышения оклада уже выполнена");

        _employee.EnsureEmployed();
        double previousSalary = _employee.Salary;
        _employee.RaiseSalary(_percent, _maxAmount);
        _previousSalary = previousSalary;
    }

    public void Undo()
    {
        double previousSalary = _previousSalary
            ?? throw new InvalidOperationException("Команда повышения оклада ещё не выполнялась");

        _employee.RestoreSalary(previousSalary);
        _previousSalary = null;
    }
}

public sealed class DismissCommand : IHrCommand
{
    private readonly Department _department;
    private readonly Employee _employee;
    private EmployeeState? _previousState;
    private int _previousIndex;

    public DismissCommand(Department department, Employee employee)
    {
        _department = department ?? throw new ArgumentNullException(nameof(department));
        _employee = employee ?? throw new ArgumentNullException(nameof(employee));
    }

    public void Execute()
    {
        if (_previousState != null)
            throw new InvalidOperationException("Команда увольнения уже выполнена");

        int index = _department.IndexOf(_employee);
        if (index < 0)
            throw new InvalidOperationException("Сотрудник не числится в отделе");

        EmployeeState previousState = _employee.State;
        _employee.Dismiss();
        _department.Fire(_employee.Id);
        _previousState = previousState;
        _previousIndex = index;
    }

    public void Undo()
    {
        EmployeeState previousState = _previousState
            ?? throw new InvalidOperationException("Команда увольнения ещё не выполнялась");

        _department.Insert(_previousIndex, _employee);
        _employee.RestoreState(previousState);
        _previousState = null;
    }
}
