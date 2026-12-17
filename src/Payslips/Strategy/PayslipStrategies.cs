public interface IEarningsStrategy<in TEmployee> where TEmployee : Employee
{
    string Title { get; }
    IReadOnlyList<PayslipLine> Calculate(TEmployee employee, IBonusPolicy? departmentPolicy);
}

public interface IDeductionStrategy
{
    IReadOnlyList<PayslipLine> Calculate(decimal grossPayment);
}

public sealed class HourlyEarnings : IEarningsStrategy<HourlyEmployee>
{
    public string Title => "Расчётный лист (почасовая оплата)";

    public IReadOnlyList<PayslipLine> Calculate(HourlyEmployee employee, IBonusPolicy? departmentPolicy) =>
        PayslipLines.Earnings(employee, $"Оплата за часы ({employee.HoursPerWeek} ч/нед)", departmentPolicy);
}

public sealed class SalariedEarnings : IEarningsStrategy<SalariedEmployee>
{
    public string Title => "Расчётный лист (оклад)";

    public IReadOnlyList<PayslipLine> Calculate(SalariedEmployee employee, IBonusPolicy? departmentPolicy) =>
        PayslipLines.Earnings(employee, "Оклад", departmentPolicy);
}

public sealed class TaxDeductions : IDeductionStrategy
{
    private readonly IPayrollSettings _settings;

    public TaxDeductions(IPayrollSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public IReadOnlyList<PayslipLine> Calculate(decimal grossPayment) =>
        PayslipLines.Taxes(grossPayment, _settings);
}

public sealed class AdvanceDeductions : IDeductionStrategy
{
    private readonly IDeductionStrategy _inner;
    private readonly decimal _advance;

    public AdvanceDeductions(IDeductionStrategy inner, decimal advance)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        if (advance < 0m)
            throw new ArgumentOutOfRangeException(nameof(advance), "Аванс не может быть отрицательным");
        _advance = advance;
    }

    public IReadOnlyList<PayslipLine> Calculate(decimal grossPayment)
    {
        var lines = _inner.Calculate(grossPayment).ToList();
        if (_advance > 0m)
            lines.Add(new PayslipLine("Выданный аванс", _advance));
        return lines;
    }
}
