public sealed class MacroCommand : IHrCommand
{
    private readonly IHrCommand[] _commands;
    private bool _isExecuted;

    public MacroCommand(params IHrCommand[] commands)
    {
        if (commands == null)
            throw new ArgumentNullException(nameof(commands));
        if (commands.Any(command => command == null))
            throw new ArgumentException("Составная команда не может содержать null", nameof(commands));
        _commands = commands.ToArray();
    }

    public void Execute()
    {
        if (_isExecuted)
            throw new InvalidOperationException("Составная команда уже выполнена");

        int executed = 0;
        try
        {
            for (; executed < _commands.Length; executed++)
                _commands[executed].Execute();
        }
        catch
        {
            for (int i = executed - 1; i >= 0; i--)
                _commands[i].Undo();
            throw;
        }
        _isExecuted = true;
    }

    public void Undo()
    {
        if (!_isExecuted)
            throw new InvalidOperationException("Составная команда ещё не выполнялась");

        int index = _commands.Length - 1;
        try
        {
            for (; index >= 0; index--)
                _commands[index].Undo();
        }
        catch
        {
            for (int i = index + 1; i < _commands.Length; i++)
                _commands[i].Execute();
            throw;
        }
        _isExecuted = false;
    }
}
