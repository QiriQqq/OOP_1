public sealed class ExternalHrRow
{
    public string FullName { get; }
    public string HireDate { get; }
    public long SalaryKopecks { get; }

    public ExternalHrRow(string fullName, string hireDate, long salaryKopecks)
    {
        FullName = fullName;
        HireDate = hireDate;
        SalaryKopecks = salaryKopecks;
    }
}

public sealed class ExternalHrExport
{
    public int Code { get; }
    public IReadOnlyList<ExternalHrRow> Rows { get; }

    public ExternalHrExport(int code, IEnumerable<ExternalHrRow> rows)
    {
        Code = code;
        Rows = Array.AsReadOnly((rows ?? Array.Empty<ExternalHrRow>()).ToArray());
    }
}

public interface IExternalHrSystem
{
    ExternalHrExport Export();
}

public sealed class ExternalHrSystem : IExternalHrSystem
{
    private readonly ExternalHrExport _export;

    public ExternalHrSystem(int responseCode, IEnumerable<ExternalHrRow> rows)
    {
        _export = new ExternalHrExport(responseCode, rows);
    }

    public ExternalHrExport Export() => _export;
}
