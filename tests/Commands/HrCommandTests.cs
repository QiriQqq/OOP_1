using Xunit;

public class HrCommandTests
{
    private sealed record Snapshot(Type State, double Salary, int SourceIndex, int TargetIndex, double Payment);

    private static Snapshot Take(SalariedEmployee employee, Department source, Department target) =>
        new(employee.State.GetType(), employee.Salary, source.IndexOf(employee),
            target.IndexOf(employee), employee.CalculatePayment());

    private static (Department Source, Department Target, SalariedEmployee Employee) Arrange()
    {
        var source = new Department(5);
        var target = new Department(5);
        source.Hire(TestData.Salaried(30000));
        SalariedEmployee employee = TestData.Salaried(50000, new PercentBonus(10));
        source.Hire(employee);
        source.Hire(TestData.Salaried(40000));
        return (source, target, employee);
    }

    [Fact]
    public void Hire_and_undo_restore_candidate_outside_department()
    {
        var department = new Department(2);
        var target = new Department(2);
        SalariedEmployee candidate = TestData.Salaried(state: new CandidateState());
        Snapshot initial = Take(candidate, department, target);
        var command = new HireCommand(department, candidate);

        command.Execute();
        Assert.IsType<ProbationState>(candidate.State);
        Assert.Contains(candidate, department);

        command.Undo();
        Assert.Equal(initial, Take(candidate, department, target));
    }

    [Fact]
    public void Transfer_and_undo_restore_department_and_position_in_it()
    {
        var (source, target, employee) = Arrange();
        Employee[] initialStaff = source.GetEmployeesSnapshot();
        Snapshot initial = Take(employee, source, target);
        var command = new TransferCommand(employee, source, target);

        command.Execute();
        Assert.DoesNotContain(employee, source);
        Assert.Contains(employee, target);

        command.Undo();
        Assert.Equal(initial, Take(employee, source, target));
        Assert.Equal(initialStaff, source.GetEmployeesSnapshot());
    }

    [Fact]
    public void Raise_and_undo_restore_exact_salary_even_when_raise_is_capped()
    {
        var (source, target, employee) = Arrange();
        Snapshot initial = Take(employee, source, target);
        var command = new RaiseSalaryCommand(employee, 33.3, 1234.56);

        command.Execute();
        Assert.Equal(51234.56, employee.Salary);

        command.Undo();
        Assert.Equal(initial, Take(employee, source, target));
    }

    [Fact]
    public void Dismiss_and_undo_restore_state_and_place_in_department()
    {
        var (source, target, employee) = Arrange();
        Employee[] initialStaff = source.GetEmployeesSnapshot();
        Snapshot initial = Take(employee, source, target);
        var command = new DismissCommand(source, employee);

        command.Execute();
        Assert.IsType<DismissedState>(employee.State);
        Assert.DoesNotContain(employee, source);

        command.Undo();
        Assert.Equal(initial, Take(employee, source, target));
        Assert.Equal(initialStaff, source.GetEmployeesSnapshot());
    }

    [Fact]
    public void Failed_hire_leaves_candidate_unchanged()
    {
        var department = new Department(0);
        SalariedEmployee candidate = TestData.Salaried(state: new CandidateState());

        Assert.Throws<InvalidOperationException>(() => new HireCommand(department, candidate).Execute());
        Assert.IsType<CandidateState>(candidate.State);
    }

    [Fact]
    public void Failed_transfer_leaves_departments_unchanged()
    {
        var (source, _, employee) = Arrange();
        var full = new Department(0);

        Assert.Throws<InvalidOperationException>(() => new TransferCommand(employee, source, full).Execute());
        Assert.Equal(1, source.IndexOf(employee));
    }

    [Fact]
    public void Failed_dismissal_keeps_employee_in_department()
    {
        var department = new Department(1);
        SalariedEmployee employee = TestData.Salaried(state: new OnLeaveState());
        department.Hire(employee);

        Assert.Throws<InvalidOperationException>(() => new DismissCommand(department, employee).Execute());
        Assert.Contains(employee, department);
    }

    [Fact]
    public void Raise_is_rejected_for_dismissed_employee()
    {
        SalariedEmployee employee = TestData.Salaried(state: new DismissedState());

        Assert.Throws<InvalidOperationException>(() => new RaiseSalaryCommand(employee, 10).Execute());
        Assert.Equal(60000, employee.Salary);
    }

    [Fact]
    public void Command_cannot_be_executed_twice_or_undone_before_execution()
    {
        var command = new RaiseSalaryCommand(TestData.Salaried(), 10);

        Assert.Throws<InvalidOperationException>(() => command.Undo());
        command.Execute();
        Assert.Throws<InvalidOperationException>(() => command.Execute());
    }
}
