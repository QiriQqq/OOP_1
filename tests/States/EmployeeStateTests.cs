using Xunit;

public class EmployeeStateTests
{
    private static Employee CreateEmployee(Type stateType)
    {
        var state = (EmployeeState)Activator.CreateInstance(stateType)!;
        return TestData.Salaried(60000, new PercentBonus(10), state: state);
    }

    private static Action Event(Employee employee, string name) => name switch
    {
        nameof(Employee.Hire) => employee.Hire,
        nameof(Employee.CompleteProbation) => employee.CompleteProbation,
        nameof(Employee.GoOnLeave) => employee.GoOnLeave,
        nameof(Employee.ReturnFromLeave) => employee.ReturnFromLeave,
        nameof(Employee.Dismiss) => employee.Dismiss,
        _ => throw new ArgumentException(name)
    };

    [Theory]
    [InlineData(typeof(CandidateState), nameof(Employee.Hire), typeof(ProbationState))]
    [InlineData(typeof(ProbationState), nameof(Employee.CompleteProbation), typeof(StaffState))]
    [InlineData(typeof(ProbationState), nameof(Employee.Dismiss), typeof(DismissedState))]
    [InlineData(typeof(StaffState), nameof(Employee.GoOnLeave), typeof(OnLeaveState))]
    [InlineData(typeof(StaffState), nameof(Employee.Dismiss), typeof(DismissedState))]
    [InlineData(typeof(OnLeaveState), nameof(Employee.ReturnFromLeave), typeof(StaffState))]
    public void Allowed_transition_changes_state(Type from, string eventName, Type to)
    {
        Employee employee = CreateEmployee(from);

        Event(employee, eventName)();

        Assert.IsType(to, employee.State);
    }

    [Theory]
    [InlineData(typeof(CandidateState), nameof(Employee.CompleteProbation))]
    [InlineData(typeof(CandidateState), nameof(Employee.GoOnLeave))]
    [InlineData(typeof(CandidateState), nameof(Employee.ReturnFromLeave))]
    [InlineData(typeof(CandidateState), nameof(Employee.Dismiss))]
    [InlineData(typeof(ProbationState), nameof(Employee.Hire))]
    [InlineData(typeof(ProbationState), nameof(Employee.GoOnLeave))]
    [InlineData(typeof(ProbationState), nameof(Employee.ReturnFromLeave))]
    [InlineData(typeof(StaffState), nameof(Employee.Hire))]
    [InlineData(typeof(StaffState), nameof(Employee.CompleteProbation))]
    [InlineData(typeof(StaffState), nameof(Employee.ReturnFromLeave))]
    [InlineData(typeof(OnLeaveState), nameof(Employee.Hire))]
    [InlineData(typeof(OnLeaveState), nameof(Employee.CompleteProbation))]
    [InlineData(typeof(OnLeaveState), nameof(Employee.GoOnLeave))]
    [InlineData(typeof(OnLeaveState), nameof(Employee.Dismiss))]
    [InlineData(typeof(DismissedState), nameof(Employee.Hire))]
    [InlineData(typeof(DismissedState), nameof(Employee.CompleteProbation))]
    [InlineData(typeof(DismissedState), nameof(Employee.GoOnLeave))]
    [InlineData(typeof(DismissedState), nameof(Employee.ReturnFromLeave))]
    [InlineData(typeof(DismissedState), nameof(Employee.Dismiss))]
    public void Forbidden_transition_is_rejected_and_state_is_kept(Type from, string eventName)
    {
        Employee employee = CreateEmployee(from);
        EmployeeState before = employee.State;

        Assert.Throws<InvalidOperationException>(Event(employee, eventName));
        Assert.Same(before, employee.State);
    }

    [Theory]
    [InlineData(typeof(CandidateState), 60000.0)]
    [InlineData(typeof(ProbationState), 60000.0)]
    [InlineData(typeof(StaffState), 66000.0)]
    [InlineData(typeof(OnLeaveState), 60000.0)]
    [InlineData(typeof(DismissedState), 60000.0)]
    public void Bonus_is_paid_only_to_staff(Type stateType, double expected)
    {
        Assert.Equal(expected, CreateEmployee(stateType).CalculatePayment());
    }

    [Theory]
    [InlineData(typeof(CandidateState))]
    [InlineData(typeof(ProbationState))]
    [InlineData(typeof(StaffState))]
    [InlineData(typeof(OnLeaveState))]
    [InlineData(typeof(DismissedState))]
    public void Invariants_are_protected_in_every_state(Type stateType)
    {
        Employee employee = CreateEmployee(stateType);

        Assert.Throws<ArgumentException>(() => employee.ChangeHoursPerWeek(0));
        Assert.Throws<ArgumentException>(() => employee.RenewContract(0));
        Assert.Throws<ArgumentNullException>(() => employee.SetBonusPolicy(null!));
    }

    [Fact]
    public void Employee_is_in_staff_by_default()
    {
        Assert.IsType<StaffState>(TestData.Salaried().State);
    }

    [Fact]
    public void Factory_passes_initial_state_to_employee()
    {
        var data = new EmployeeCreationData("Тестовый Кандидат", TestData.Position, TestData.Grade,
            TestData.WorkFormat, 40, TestData.HireDate, "Тестовый", 500, TestData.NoBonus,
            state: new CandidateState());

        Employee employee = new EmployeeFactory().Create(EmployeeTypes.Hourly, data);

        Assert.IsType<CandidateState>(employee.State);
    }
}
