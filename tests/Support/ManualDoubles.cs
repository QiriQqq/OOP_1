public sealed class FixedTimeProvider : ITimeProvider
{
    public DateTime Now { get; }

    public FixedTimeProvider(DateTime now)
    {
        Now = now;
    }
}

public sealed class FixedRandomSource : IRandomSource
{
    private readonly int _value;

    public FixedRandomSource(int value)
    {
        _value = value;
    }

    public int Next(int maxExclusive) => _value;
}

public sealed class InMemoryEmployeeStorage : IEmployeeStorage
{
    private readonly List<Employee> _employees = new();

    public void Save(Employee employee)
    {
        _employees.Add(employee);
    }

    public IReadOnlyList<Employee> GetAll() => _employees.ToArray();
}

public sealed class FixedPayrollSettings : IPayrollSettings
{
    public decimal IncomeTaxRate { get; }
    public decimal SocialContributionRate { get; }

    public FixedPayrollSettings(decimal incomeTaxRate, decimal socialContributionRate)
    {
        IncomeTaxRate = incomeTaxRate;
        SocialContributionRate = socialContributionRate;
    }
}


public sealed class StubExternalHrSystem : IExternalHrSystem
{
    private readonly ExternalHrExport _export;

    public int ExportCount { get; private set; }

    public StubExternalHrSystem(int code, params ExternalHrRow[] rows)
    {
        _export = new ExternalHrExport(code, rows);
    }

    public ExternalHrExport Export()
    {
        ExportCount++;
        return _export;
    }
}

public sealed class FixedFundNode : IOrgNode
{
    private readonly double _fund;

    public string Name { get; }

    public FixedFundNode(string name, double fund)
    {
        Name = name;
        _fund = fund;
    }

    public double PayrollFund() => _fund;

    public bool Contains(IOrgNode node) => ReferenceEquals(this, node);
}

public sealed class FailingAccessService : IAccessService
{
    public void Grant(Employee employee)
    {
        throw new InvalidOperationException("Сервис выдачи доступов недоступен");
    }

    public void Revoke(Employee employee)
    {
    }
}