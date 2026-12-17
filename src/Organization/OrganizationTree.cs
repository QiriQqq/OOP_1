public interface IOrgNode
{
    string Name { get; }
    double PayrollFund();
    bool Contains(IOrgNode node);
}

public sealed class EmployeeNode : IOrgNode
{
    private readonly Employee _employee;

    public EmployeeNode(Employee employee)
    {
        _employee = employee ?? throw new ArgumentNullException(nameof(employee));
    }

    public string Name => _employee.FullName;

    public double PayrollFund() => _employee.CalculatePayment();

    public bool Contains(IOrgNode node) => ReferenceEquals(this, node);
}

public sealed class Division : IOrgNode
{
    private readonly List<IOrgNode> _children = new();

    public string Name { get; }

    public IReadOnlyList<IOrgNode> Children => _children.ToArray();

    public Division(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название подразделения не может быть пустым", nameof(name));
        Name = name;
    }

    public void Add(IOrgNode child)
    {
        if (child == null)
            throw new ArgumentNullException(nameof(child));
        if (child.Contains(this))
            throw new ArgumentException("Подразделение не может оказаться собственным потомком", nameof(child));
        if (_children.Contains(child))
            throw new ArgumentException("Узел уже входит в подразделение", nameof(child));
        _children.Add(child);
    }

    public bool Remove(IOrgNode child) => _children.Remove(child);

    public double PayrollFund()
    {
        double sum = 0;
        foreach (IOrgNode child in _children)
            sum += child.PayrollFund();
        return sum;
    }

    public bool Contains(IOrgNode node)
    {
        if (ReferenceEquals(this, node))
            return true;
        foreach (IOrgNode child in _children)
            if (child.Contains(node))
                return true;
        return false;
    }
}
