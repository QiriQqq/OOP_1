using NSubstitute;
using Xunit;

public class DepartmentBonusStrategyTests
{
    private static Department CreateDepartment(IBonusPolicy? policy = null)
    {
        var department = new Department(5, policy);
        department.Hire(TestData.Salaried(60000));
        department.Hire(TestData.Salaried(40000));
        return department;
    }

    [Fact]
    public void Same_department_gives_different_results_with_different_strategies()
    {
        Department department = CreateDepartment(new PercentBonus(10));
        Assert.Equal(110000, department.TotalPayroll());

        department.SetBonusPolicy(new FixedPlanBonus(8000, true));
        Assert.Equal(116000, department.TotalPayroll());

        department.SetBonusPolicy(new LaborParticipationBonus(10000, 1.5));
        Assert.Equal(130000, department.TotalPayroll());
    }

    [Fact]
    public void Fixed_bonus_is_not_paid_when_plan_is_not_completed()
    {
        Department department = CreateDepartment(new FixedPlanBonus(8000, false));

        Assert.Equal(100000, department.TotalPayroll());
    }

    [Fact]
    public void Department_without_strategy_uses_personal_policy_of_employee()
    {
        var department = new Department(2);
        department.Hire(TestData.Salaried(60000, new PercentBonus(5)));

        Assert.Equal(63000, department.TotalPayroll());
    }

    [Fact]
    public void Department_strategy_does_not_overwrite_personal_policy()
    {
        Employee employee = TestData.Salaried(60000, new PercentBonus(5));
        var department = new Department(2, new PercentBonus(20));
        department.Hire(employee);

        Assert.Equal(72000, department.PaymentFor(employee));
        Assert.Equal(63000, employee.CalculatePayment());
    }

    [Fact]
    public void Department_delegates_calculation_to_strategy()
    {
        var policy = Substitute.For<IBonusPolicy>();
        policy.CalculateBonus(60000).Returns(123);
        var department = new Department(2, policy);
        department.Hire(TestData.Salaried(60000));

        Assert.Equal(60123, department.TotalPayroll());
        policy.Received(1).CalculateBonus(60000);
    }

    [Fact]
    public void Department_strategy_gives_no_bonus_to_employee_outside_staff()
    {
        var department = new Department(2, new PercentBonus(10));
        department.Hire(TestData.Salaried(60000, state: new ProbationState()));

        Assert.Equal(60000, department.TotalPayroll());
    }

    [Fact]
    public void Null_strategy_is_rejected_by_setter()
    {
        Assert.Throws<ArgumentNullException>(() => CreateDepartment().SetBonusPolicy(null!));
    }

    [Theory]
    [InlineData(-1.0, 1.0)]
    [InlineData(1000.0, -0.1)]
    [InlineData(1000.0, 2.1)]
    public void Labor_participation_bonus_rejects_invalid_parameters(double baseAmount, double coefficient)
    {
        Assert.Throws<ArgumentException>(() => new LaborParticipationBonus(baseAmount, coefficient));
    }
}
