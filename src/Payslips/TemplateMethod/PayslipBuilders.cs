public abstract class PayslipBuilder<TEmployee> where TEmployee : Employee
{
    private readonly IPayrollSettings _settings;

    protected PayslipBuilder(IPayrollSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public Payslip Build(TEmployee employee, IBonusPolicy? departmentPolicy = null)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));

        IReadOnlyList<PayslipLine> earnings = Earnings(employee, departmentPolicy);
        IReadOnlyList<PayslipLine> deductions = Deductions(earnings.Sum(line => line.Amount));
        return new Payslip(Title, employee.FullName, earnings, deductions);
    }

    protected abstract string Title { get; }

    protected abstract IReadOnlyList<PayslipLine> Earnings(TEmployee employee, IBonusPolicy? departmentPolicy);

    protected virtual IReadOnlyList<PayslipLine> Deductions(decimal grossPayment) =>
        PayslipLines.Taxes(grossPayment, _settings);
}

public class HourlyPayslipBuilder : PayslipBuilder<HourlyEmployee>
{
    public HourlyPayslipBuilder(IPayrollSettings settings) : base(settings)
    {
    }

    protected override string Title => "Расчётный лист (почасовая оплата)";

    protected override IReadOnlyList<PayslipLine> Earnings(HourlyEmployee employee, IBonusPolicy? departmentPolicy) =>
        PayslipLines.Earnings(employee, $"Оплата за часы ({employee.HoursPerWeek} ч/нед)", departmentPolicy);
}

public class SalariedPayslipBuilder : PayslipBuilder<SalariedEmployee>
{
    private readonly decimal _advance;

    public SalariedPayslipBuilder(IPayrollSettings settings, decimal advance = 0m) : base(settings)
    {
        if (advance < 0m)
            throw new ArgumentOutOfRangeException(nameof(advance), "Аванс не может быть отрицательным");
        _advance = advance;
    }

    protected override string Title => "Расчётный лист (оклад)";

    protected override IReadOnlyList<PayslipLine> Earnings(SalariedEmployee employee, IBonusPolicy? departmentPolicy) =>
        PayslipLines.Earnings(employee, "Оклад", departmentPolicy);

    protected override IReadOnlyList<PayslipLine> Deductions(decimal grossPayment)
    {
        var lines = base.Deductions(grossPayment).ToList();
        if (_advance > 0m)
            lines.Add(new PayslipLine("Выданный аванс", _advance));
        return lines;
    }
}
