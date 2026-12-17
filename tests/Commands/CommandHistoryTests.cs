using NSubstitute;
using Xunit;

public class CommandHistoryTests
{
    private sealed class RecordingCommand : IHrCommand
    {
        private readonly string _name;
        private readonly List<string> _log;

        public RecordingCommand(string name, List<string> log)
        {
            _name = name;
            _log = log;
        }

        public void Execute() => _log.Add($"execute {_name}");
        public void Undo() => _log.Add($"undo {_name}");
    }

    [Fact]
    public void History_undoes_several_steps_in_reverse_order()
    {
        SalariedEmployee employee = TestData.Salaried(50000);
        var history = new CommandHistory();
        history.Execute(new RaiseSalaryCommand(employee, 10));
        history.Execute(new RaiseSalaryCommand(employee, 20));
        history.Execute(new RaiseSalaryCommand(employee, 50));

        Assert.Equal(2, history.Undo(2));
        Assert.Equal(55000, employee.Salary);
        Assert.True(history.UndoLast());
        Assert.Equal(50000, employee.Salary);
        Assert.False(history.UndoLast());
    }

    [Fact]
    public void History_is_limited_by_capacity()
    {
        var log = new List<string>();
        var history = new CommandHistory(2);
        history.Execute(new RecordingCommand("A", log));
        history.Execute(new RecordingCommand("B", log));
        history.Execute(new RecordingCommand("C", log));

        Assert.Equal(2, history.Count);
        Assert.Equal(2, history.Undo(10));
        Assert.DoesNotContain("undo A", log);
    }

    [Fact]
    public void Cleared_history_has_nothing_to_undo()
    {
        var history = new CommandHistory();
        history.Execute(new RecordingCommand("A", new List<string>()));

        history.Clear();

        Assert.Equal(0, history.Count);
        Assert.False(history.UndoLast());
    }

    [Fact]
    public void Failed_command_is_not_recorded()
    {
        var history = new CommandHistory();
        SalariedEmployee employee = TestData.Salaried(state: new DismissedState());

        Assert.Throws<InvalidOperationException>(() => history.Execute(new RaiseSalaryCommand(employee, 10)));
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Command_stays_in_history_when_undo_fails()
    {
        var command = Substitute.For<IHrCommand>();
        command.When(x => x.Undo()).Do(_ => throw new InvalidOperationException());
        var history = new CommandHistory();
        history.Execute(command);

        Assert.Throws<InvalidOperationException>(() => history.UndoLast());
        Assert.Equal(1, history.Count);
    }

    [Fact]
    public void Macro_command_executes_in_order_and_undoes_in_reverse()
    {
        var log = new List<string>();
        var macro = new MacroCommand(
            new RecordingCommand("A", log), new RecordingCommand("B", log), new RecordingCommand("C", log));

        macro.Execute();
        macro.Undo();

        Assert.Equal(new[] { "execute A", "execute B", "execute C", "undo C", "undo B", "undo A" }, log);
    }

    [Fact]
    public void Macro_command_rolls_back_executed_part_on_failure()
    {
        var department = new Department(2);
        var target = new Department(0);
        SalariedEmployee employee = TestData.Salaried(50000);
        department.Hire(employee);
        var macro = new MacroCommand(
            new RaiseSalaryCommand(employee, 10),
            new TransferCommand(employee, department, target));

        Assert.Throws<InvalidOperationException>(() => macro.Execute());
        Assert.Equal(50000, employee.Salary);
        Assert.Contains(employee, department);
    }

    [Fact]
    public void Macro_command_of_hr_operations_returns_initial_state_after_undo()
    {
        var department = new Department(2);
        var target = new Department(2);
        SalariedEmployee employee = TestData.Salaried(50000, state: new CandidateState());
        var history = new CommandHistory();

        history.Execute(new MacroCommand(
            new HireCommand(department, employee),
            new TransferCommand(employee, department, target),
            new RaiseSalaryCommand(employee, 10),
            new DismissCommand(target, employee)));
        history.UndoLast();

        Assert.IsType<CandidateState>(employee.State);
        Assert.Equal(50000, employee.Salary);
        Assert.Empty(department);
        Assert.Empty(target);
    }
}
