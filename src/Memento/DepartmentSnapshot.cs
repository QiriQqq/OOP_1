// Хранитель: снаружи это пустой тип, прочитать или изменить содержимое нечем.
public abstract class DepartmentSnapshot
{
    private protected DepartmentSnapshot() { }
}

// Создатель: отдел сам делает снимок и сам из него восстанавливается.
public partial class Department
{
    // Содержимое видно только внутри Department, потому что класс вложенный и private.
    private sealed class SalarySnapshot : DepartmentSnapshot
    {
        public Department Owner { get; }
        public (int EmployeeId, double Salary)[] Salaries { get; }

        public SalarySnapshot(Department owner, (int EmployeeId, double Salary)[] salaries)
        {
            Owner = owner;
            Salaries = salaries;
        }
    }

    public DepartmentSnapshot CreateSnapshot() =>
        new SalarySnapshot(this, this.OfType<SalariedEmployee>().Select(e => (e.Id, e.Salary)).ToArray());

    public void RestoreSnapshot(DepartmentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot is not SalarySnapshot state || state.Owner != this)
            throw new ArgumentException("Снимок сделан другим отделом", nameof(snapshot));

        var current = this.OfType<SalariedEmployee>().ToDictionary(e => e.Id);
        foreach (var (id, salary) in state.Salaries)
            if (current.TryGetValue(id, out var employee) && employee.Salary != salary)
                employee.RestoreSalary(salary);
    }
}

public sealed class PayrollRevisionHistory
{
    private readonly Stack<DepartmentSnapshot> _snapshots = new();
    public int Count => _snapshots.Count;
    public void Save(Department department) => _snapshots.Push(department.CreateSnapshot());
    public bool Rollback(Department department)
    {
        if (_snapshots.Count == 0) return false;
        // Сначала восстановление, потом извлечение: при ошибке снимок не теряется.
        department.RestoreSnapshot(_snapshots.Peek());
        _snapshots.Pop();
        return true;
    }
}
public sealed class PayrollRevisionManager
{
    private readonly Department _department;
    private readonly PayrollRevisionHistory _history;
    public PayrollRevisionManager(Department department, PayrollRevisionHistory history) { _department = department; _history = history; }
    public bool ApplyRaise(double percent, double payrollLimit)
    {
        _history.Save(_department);
        try
        {
            foreach (var employee in _department.OfType<SalariedEmployee>()) employee.RaiseSalary(percent);
            if (_department.TotalPayroll() <= payrollLimit) return true;
            _history.Rollback(_department);
            return false;
        }
        catch { _history.Rollback(_department); throw; }
    }
}