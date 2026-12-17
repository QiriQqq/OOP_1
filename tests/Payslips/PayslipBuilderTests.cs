using System.Reflection;
using Xunit;

public class PayslipBuilderTests
{
    private static readonly IPayrollSettings Settings = new FixedPayrollSettings(0.13m, 0.03m);

    private sealed class RecordingHourlyBuilder : HourlyPayslipBuilder
    {
        public List<string> Steps { get; } = new();

        public RecordingHourlyBuilder() : base(Settings)
        {
        }

        protected override IReadOnlyList<PayslipLine> Earnings(HourlyEmployee employee, IBonusPolicy? departmentPolicy)
        {
            Steps.Add("начисления");
            return base.Earnings(employee, departmentPolicy);
        }

        protected override IReadOnlyList<PayslipLine> Deductions(decimal grossPayment)
        {
            Steps.Add($"удержания с {grossPayment:0}");
            return base.Deductions(grossPayment);
        }
    }

    private sealed class RecordingSalariedBuilder : SalariedPayslipBuilder
    {
        public List<string> Steps { get; } = new();

        public RecordingSalariedBuilder() : base(Settings)
        {
        }

        protected override IReadOnlyList<PayslipLine> Earnings(SalariedEmployee employee, IBonusPolicy? departmentPolicy)
        {
            Steps.Add("начисления");
            return base.Earnings(employee, departmentPolicy);
        }

        protected override IReadOnlyList<PayslipLine> Deductions(decimal grossPayment)
        {
            Steps.Add($"удержания с {grossPayment:0}");
            return base.Deductions(grossPayment);
        }
    }

    [Fact]
    public void Steps_run_in_the_same_order_for_both_builders()
    {
        var hourly = new RecordingHourlyBuilder();
        var salaried = new RecordingSalariedBuilder();

        hourly.Build(TestData.Hourly(35));
        salaried.Build(TestData.Salaried(60000));

        Assert.Equal(new[] { "начисления", "удержания с 70000" }, hourly.Steps);
        Assert.Equal(new[] { "начисления", "удержания с 60000" }, salaried.Steps);
    }

    [Fact]
    public void Skeleton_method_cannot_be_overridden()
    {
        MethodInfo build = typeof(PayslipBuilder<Employee>).GetMethod("Build")!;

        Assert.False(build.IsVirtual);
    }

    [Fact]
    public void Default_deductions_step_is_overridden_only_by_salaried_builder()
    {
        const BindingFlags declared = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        Assert.Null(typeof(HourlyPayslipBuilder).GetMethod("Deductions", declared));
        Assert.NotNull(typeof(SalariedPayslipBuilder).GetMethod("Deductions", declared));
    }

    [Fact]
    public void Hourly_payslip_contains_hours_payment_and_taxes()
    {
        Payslip payslip = new HourlyPayslipBuilder(Settings).Build(TestData.Hourly(35));

        Assert.Equal(70000m, payslip.GrossPayment);
        Assert.Equal(11200m, payslip.TotalDeductions);
        Assert.Equal(58800m, payslip.NetPayment);
    }

    [Fact]
    public void Salaried_payslip_shows_bonus_and_deducts_advance()
    {
        Payslip payslip = new SalariedPayslipBuilder(Settings, 20000m)
            .Build(TestData.Salaried(60000, new PercentBonus(5)));

        Assert.Equal(new[] { "Оклад", "Премия" }, payslip.Earnings.Select(line => line.Name));
        Assert.Equal(63000m, payslip.GrossPayment);
        Assert.Equal(32920m, payslip.NetPayment);
    }

    [Fact]
    public void Payslip_uses_department_strategy_when_it_is_passed()
    {
        var department = new Department(1, new FixedPlanBonus(8000, true));
        SalariedEmployee employee = TestData.Salaried(60000, new PercentBonus(5));
        department.Hire(employee);

        Payslip payslip = new SalariedPayslipBuilder(Settings).Build(employee, department.BonusPolicy);

        Assert.Equal(68000m, payslip.GrossPayment);
    }

    [Fact]
    public void Advance_greater_than_payment_is_rejected()
    {
        var builder = new SalariedPayslipBuilder(Settings, 100000m);

        Assert.Throws<InvalidOperationException>(() => builder.Build(TestData.Salaried(60000)));
    }
}
