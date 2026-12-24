public class SalariedEmployee : Employee
{
    public const double MIN_SALARY = 20000.0;
    private double _salary;

    public SalariedEmployee(
        string fullName, Position position, Grade grade, WorkFormat workFormat,
        int hoursPerWeek, DateTime hireDate, string employmentType, double hourlyRate,
        double salary, IBonusPolicy bonusPolicy, EmployeeState? state = null)
        : base(fullName, position, grade, workFormat, hoursPerWeek, hireDate,
               employmentType, hourlyRate, bonusPolicy, state, () => CheckSalary(salary))
    {
        _salary = salary;
    }

    public double Salary => _salary;

    // Выплата, какой она будет при другом окладе: с той же премией и статусом.
    internal double PaymentForSalary(double salary, IBonusPolicy? departmentPolicy) =>
        PaymentFromBase(salary, departmentPolicy);

    private static void CheckSalary(double salary)
    {
        if (salary < MIN_SALARY)
            throw new ArgumentException($"Оклад не может быть ниже, чем {MIN_SALARY}");
    }

    public void RaiseSalary(double percent, double maxAmount)
    {
        if (percent <= 0)
            throw new ArgumentException("Процент повышения должен быть положительным");
        if (maxAmount < 0)
            throw new ArgumentException("Максимальная сумма повышения не может быть отрицательной");
        double previous = _salary;
        double increase = _salary * percent / 100.0;
        if (increase > maxAmount)
            increase = maxAmount;
        _salary += increase;
        PublishChange("Изменение оклада", previous, _salary);
    }

    public void RaiseSalary(double percent)
    {
        RaiseSalary(percent, double.MaxValue);
    }

    internal void RestoreSalary(double salary)
    {
        CheckSalary(salary);
        double previous = _salary;
        _salary = salary;
        PublishChange("Восстановление оклада", previous, _salary);
    }

    protected override double CalculateBasePayment() => _salary;
    protected override string PaymentKind => $"оклад {_salary:0.00}";
}
