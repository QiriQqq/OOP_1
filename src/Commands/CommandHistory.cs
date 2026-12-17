public sealed class CommandHistory
{
    private readonly LinkedList<IHrCommand> _executed = new();
    private readonly int _capacity;

    public CommandHistory(int capacity = 100)
    {
        if (capacity < 1)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Размер журнала должен быть не меньше 1");
        _capacity = capacity;
    }

    public int Count => _executed.Count;

    public void Execute(IHrCommand command)
    {
        if (command == null)
            throw new ArgumentNullException(nameof(command));

        command.Execute();
        _executed.AddLast(command);
        if (_executed.Count > _capacity)
            _executed.RemoveFirst();
    }

    public bool UndoLast()
    {
        if (_executed.Last == null)
            return false;

        _executed.Last.Value.Undo();
        _executed.RemoveLast();
        return true;
    }

    public int Undo(int steps)
    {
        if (steps < 0)
            throw new ArgumentOutOfRangeException(nameof(steps), "Число шагов не может быть отрицательным");

        int undone = 0;
        while (undone < steps && UndoLast())
            undone++;
        return undone;
    }

    public void Clear() => _executed.Clear();
}
