using System.Collections;

public partial class Department : IEnumerable<Employee>
{
    private Employee[] _employees;
    private int _count;
    private IBonusPolicy? _bonusPolicy;

    public Department(int capacity, IBonusPolicy? bonusPolicy = null)
    {
        _employees = new Employee[capacity];
        _count = 0;
        _bonusPolicy = bonusPolicy;
    }

    public IBonusPolicy? BonusPolicy => _bonusPolicy;
    public int Count => _count;
    public bool HasFreeSeat => _count < _employees.Length;
    public event EventHandler<EmployeeChangedEventArgs>? EmployeeChanged;
    private void OnEmployeeChanged(object? sender, EmployeeChangedEventArgs e) => Publish(e);
    private void Publish(EmployeeChangedEventArgs e)
    {
        var handlers = EmployeeChanged?.GetInvocationList();
        if (handlers == null) return;
        foreach (EventHandler<EmployeeChangedEventArgs> handler in handlers) { try { handler(this, e); } catch (Exception ex) { System.Diagnostics.Trace.TraceError($"Ошибка подписчика: {ex}"); } }
    }

    public void SetBonusPolicy(IBonusPolicy bonusPolicy)
    {
        ArgumentNullException.ThrowIfNull(bonusPolicy);
        var previous = GetEmployeesSnapshot().Select(e => (Employee: e, Payment: PaymentFor(e))).ToArray();
        _bonusPolicy = bonusPolicy;
        foreach (var (employee, payment) in previous)
            Publish(new EmployeeChangedEventArgs(employee.Id, employee.FullName, "Изменение схемы премирования",
                payment, PaymentFor(employee), DateTime.UtcNow));
    }

    public double PaymentFor(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));
        return employee.CalculatePayment(_bonusPolicy);
    }

    public int IndexOf(Employee employee) => Array.IndexOf(_employees, employee, 0, _count);

    public bool Contains(Employee employee) => IndexOf(employee) >= 0;

    public void Hire(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee), "Сотрудник не может быть null");
        if (_count == _employees.Length)
            throw new ArgumentException("В отделе нет свободных мест");
        _employees[_count++] = employee;
        employee.DomainChanged += OnEmployeeChanged;
        Publish(new EmployeeChangedEventArgs(employee.Id, employee.FullName, "Приём сотрудника", 0, 1, DateTime.UtcNow));
    }

    public bool Fire(int id)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_employees[i].Id == id)
            {
                Employee removed = _employees[i];
                removed.DomainChanged -= OnEmployeeChanged;
                for (int j = i; j < _count - 1; j++)
                    _employees[j] = _employees[j + 1];
                _count--;
                _employees[_count] = null!;
                Publish(new EmployeeChangedEventArgs(removed.Id, removed.FullName, "Увольнение сотрудника", 1, 0, DateTime.UtcNow));
                return true;
            }
        }
        return false;
    }

    public Employee[] Disband()
    {
        Employee[] released = GetEmployeesSnapshot();
        foreach (var employee in released)
            employee.DomainChanged -= OnEmployeeChanged;
        Array.Clear(_employees, 0, _count);
        _count = 0;
        foreach (var employee in released)
            Publish(new EmployeeChangedEventArgs(employee.Id, employee.FullName, "Роспуск отдела", 1, 0, DateTime.UtcNow));
        return released;
    }

    public double TotalPayroll()
    {
        double sum = 0;
        for (int i = 0; i < _count; i++)
            sum += PaymentFor(_employees[i]);
        return sum;
    }

    public double AveragePayment()
    {
        if (_count == 0) return 0;
        return TotalPayroll() / _count;
    }

    public Employee? MostLoaded()
    {
        if (_count == 0) return null;
        Employee result = _employees[0];
        for (int i = 1; i < _count; i++)
            if (_employees[i].HoursPerWeek > result.HoursPerWeek)
                result = _employees[i];
        return result;
    }

    public Employee[] GetEmployeesSnapshot()
    {
        Employee[] copy = new Employee[_count];
        Array.Copy(_employees, copy, _count);
        return copy;
    }

    public IEnumerator<Employee> GetEnumerator()
    {
        for (int i = 0; i < _count; i++)
            yield return _employees[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal void EnsureCanAccept(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));
        if (Contains(employee))
            throw new InvalidOperationException("Сотрудник уже числится в отделе");
        if (!HasFreeSeat)
            throw new InvalidOperationException("В отделе нет свободных мест");
    }

    internal void Insert(int index, Employee employee)
    {
        EnsureCanAccept(employee);
        int position = Math.Clamp(index, 0, _count);
        Array.Copy(_employees, position, _employees, position + 1, _count - position);
        _employees[position] = employee;
        _count++;
        employee.DomainChanged += OnEmployeeChanged;
        Publish(new EmployeeChangedEventArgs(employee.Id, employee.FullName, "Восстановление сотрудника", 0, 1, DateTime.UtcNow));
    }
}
