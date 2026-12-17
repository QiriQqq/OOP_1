using Xunit;

public class PayslipComposerTests
{
    private static readonly IPayrollSettings Settings = new FixedPayrollSettings(0.13m, 0.03m);

    private static void AssertSamePayslip(Payslip expected, Payslip actual)
    {
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.EmployeeName, actual.EmployeeName);
        Assert.Equal(expected.Earnings, actual.Earnings);
        Assert.Equal(expected.Deductions, actual.Deductions);
        Assert.Equal(expected.NetPayment, actual.NetPayment);
    }

    [Fact]
    public void Hourly_composer_gives_the_same_payslip_as_template_method()
    {
        HourlyEmployee employee = TestData.Hourly(35, new PercentBonus(10));

        Payslip expected = new HourlyPayslipBuilder(Settings).Build(employee);
        Payslip actual = new PayslipComposer<HourlyEmployee>(new HourlyEarnings(), new TaxDeductions(Settings))
            .Build(employee);

        AssertSamePayslip(expected, actual);
    }

    [Fact]
    public void Salaried_composer_gives_the_same_payslip_as_template_method()
    {
        SalariedEmployee employee = TestData.Salaried(60000, new PercentBonus(5));

        Payslip expected = new SalariedPayslipBuilder(Settings, 20000m).Build(employee);
        Payslip actual = new PayslipComposer<SalariedEmployee>(
                new SalariedEarnings(), new AdvanceDeductions(new TaxDeductions(Settings), 20000m))
            .Build(employee);

        AssertSamePayslip(expected, actual);
    }

    [Fact]
    public void Deductions_can_be_replaced_on_existing_composer()
    {
        SalariedEmployee employee = TestData.Salaried(60000);
        var composer = new PayslipComposer<SalariedEmployee>(new SalariedEarnings(), new TaxDeductions(Settings));
        Assert.Equal(50400m, composer.Build(employee).NetPayment);

        composer.SetDeductions(new AdvanceDeductions(new TaxDeductions(Settings), 10000m));

        Assert.Equal(40400m, composer.Build(employee).NetPayment);
    }

    [Fact]
    public void Advance_rule_is_reused_for_hourly_employee_without_new_class()
    {
        var composer = new PayslipComposer<HourlyEmployee>(
            new HourlyEarnings(), new AdvanceDeductions(new TaxDeductions(Settings), 10000m));

        Assert.Equal(48800m, composer.Build(TestData.Hourly(35)).NetPayment);
    }

    [Fact]
    public void Composer_rejects_null_strategies()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new PayslipComposer<HourlyEmployee>(null!, new TaxDeductions(Settings)));
        Assert.Throws<ArgumentNullException>(() =>
            new PayslipComposer<HourlyEmployee>(new HourlyEarnings(), null!));
    }
}
