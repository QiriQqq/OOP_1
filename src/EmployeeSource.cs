using System.Globalization;

public sealed record EmployeeRecord(string FullName, DateTime HireDate, double Salary);

public interface IEmployeeSource
{
    IReadOnlyList<EmployeeRecord> GetAll();
}

public sealed class EmployeeSourceException : Exception
{
    public EmployeeSourceException(string message) : base(message)
    {
    }
}

public sealed class EmployeeSourceAdapter : IEmployeeSource
{
    private const string HireDateFormat = "yyyyMMdd";
    private const double KopecksPerRuble = 100.0;
    private const int SuccessCode = 0;

    private readonly IExternalHrSystem _system;

    public EmployeeSourceAdapter(IExternalHrSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public IReadOnlyList<EmployeeRecord> GetAll()
    {
        ExternalHrExport export = _system.Export();
        if (export.Code != SuccessCode)
            throw new EmployeeSourceException(DescribeCode(export.Code));

        var records = new List<EmployeeRecord>(export.Rows.Count);
        foreach (ExternalHrRow row in export.Rows)
            records.Add(ToRecord(row));
        return records;
    }

    private static EmployeeRecord ToRecord(ExternalHrRow row)
    {
        return new EmployeeRecord(
            NormalizeName(row.FullName),
            ParseDate(row.HireDate),
            row.SalaryKopecks / KopecksPerRuble);
    }

    private static string NormalizeName(string fullName)
    {
        string[] parts = (fullName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(" ", parts);
    }

    private static DateTime ParseDate(string text)
    {
        if (!DateTime.TryParseExact(text, HireDateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date))
            throw new EmployeeSourceException($"Дата '{text}' не соответствует формату ГГГГММДД");
        return date;
    }

    private static string DescribeCode(int code) => code switch
    {
        1 => "Внешняя кадровая система отклонила запрос: недостаточно прав",
        2 => "Внешняя кадровая система недоступна",
        3 => "Внешняя кадровая система вернула выгрузку в неверном формате",
        _ => $"Внешняя кадровая система вернула неизвестный код ответа {code}"
    };
}
