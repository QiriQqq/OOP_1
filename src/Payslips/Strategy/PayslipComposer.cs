public sealed class PayslipComposer<TEmployee> where TEmployee : Employee
{
    private IEarningsStrategy<TEmployee> _earnings;
    private IDeductionStrategy _deductions;

    public PayslipComposer(IEarningsStrategy<TEmployee> earnings, IDeductionStrategy deductions)
    {
        _earnings = earnings ?? throw new ArgumentNullException(nameof(earnings));
        _deductions = deductions ?? throw new ArgumentNullException(nameof(deductions));
    }

    public void SetEarnings(IEarningsStrategy<TEmployee> earnings)
    {
        _earnings = earnings ?? throw new ArgumentNullException(nameof(earnings));
    }

    public void SetDeductions(IDeductionStrategy deductions)
    {
        _deductions = deductions ?? throw new ArgumentNullException(nameof(deductions));
    }

    public Payslip Build(TEmployee employee, IBonusPolicy? departmentPolicy = null)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));

        IReadOnlyList<PayslipLine> earnings = _earnings.Calculate(employee, departmentPolicy);
        IReadOnlyList<PayslipLine> deductions = _deductions.Calculate(earnings.Sum(line => line.Amount));
        return new Payslip(_earnings.Title, employee.FullName, earnings, deductions);
    }
}
