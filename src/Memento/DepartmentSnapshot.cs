internal sealed record EmployeeSalaryState(int EmployeeId, double Salary);
public sealed class DepartmentSnapshot
{
    internal EmployeeSalaryState[] Employees { get; }
    internal DepartmentSnapshot(EmployeeSalaryState[] employees) => Employees = employees.ToArray();
}
public static class DepartmentSnapshotExtensions
{
    public static DepartmentSnapshot CreateSnapshot(this Department department)
    {
        ArgumentNullException.ThrowIfNull(department);
        return new DepartmentSnapshot(department.OfType<SalariedEmployee>().Select(e => new EmployeeSalaryState(e.Id, e.Salary)).ToArray());
    }
    public static void RestoreSnapshot(this Department department, DepartmentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(department);
        ArgumentNullException.ThrowIfNull(snapshot);
        var current = department.OfType<SalariedEmployee>().ToDictionary(e => e.Id);
        foreach (var state in snapshot.Employees)
            if (current.TryGetValue(state.EmployeeId, out var employee)) employee.RestoreSalary(state.Salary);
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
        department.RestoreSnapshot(_snapshots.Pop());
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