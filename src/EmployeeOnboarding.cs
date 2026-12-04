public interface IDocumentVerifier
{
    void Verify(IReadOnlyList<string> documents);
}

public interface IEmployeeRegistry
{
    Employee Create(string employmentType, EmployeeCreationData data);
    void Delete(Employee employee);
}

public interface IAgreementService
{
    EmploymentAgreement Conclude(Employee employee, decimal salary, string workSchedule, int probationPeriodMonths);
    void Cancel(EmploymentAgreement agreement);
}

public interface IAccessService
{
    void Grant(Employee employee);
    void Revoke(Employee employee);
}

public sealed class DocumentVerifier : IDocumentVerifier
{
    private static readonly string[] RequiredDocuments = { "Паспорт", "СНИЛС", "ИНН" };

    public void Verify(IReadOnlyList<string> documents)
    {
        if (documents == null)
            throw new ArgumentNullException(nameof(documents));

        string[] missing = RequiredDocuments
            .Where(required => !documents.Contains(required, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        if (missing.Length > 0)
            throw new ArgumentException($"Не хватает документов: {string.Join(", ", missing)}", nameof(documents));
    }
}

public sealed class EmployeeRegistry : IEmployeeRegistry
{
    private readonly IEmployeeFactory _factory;
    private readonly List<Employee> _employees = new();

    public IReadOnlyList<Employee> All => _employees.ToArray();

    public EmployeeRegistry(IEmployeeFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public Employee Create(string employmentType, EmployeeCreationData data)
    {
        Employee employee = _factory.Create(employmentType, data);
        _employees.Add(employee);
        return employee;
    }

    public void Delete(Employee employee)
    {
        _employees.Remove(employee);
    }
}

public sealed class AgreementService : IAgreementService
{
    private readonly List<EmploymentAgreement> _agreements = new();

    public IReadOnlyList<EmploymentAgreement> All => _agreements.ToArray();

    public EmploymentAgreement Conclude(
        Employee employee, decimal salary, string workSchedule, int probationPeriodMonths)
    {
        EmploymentAgreement agreement = new EmploymentAgreementBuilder()
            .ForEmployee(employee)
            .ForPosition(employee.Position)
            .WithSalary(salary)
            .WithWorkSchedule(workSchedule)
            .WithProbationPeriod(probationPeriodMonths)
            .Build();
        _agreements.Add(agreement);
        return agreement;
    }

    public void Cancel(EmploymentAgreement agreement)
    {
        _agreements.Remove(agreement);
    }
}

public sealed class AccessService : IAccessService
{
    private readonly HashSet<int> _grantedEmployeeIds = new();

    public void Grant(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));
        _grantedEmployeeIds.Add(employee.Id);
    }

    public void Revoke(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));
        _grantedEmployeeIds.Remove(employee.Id);
    }

    public bool HasAccess(int employeeId) => _grantedEmployeeIds.Contains(employeeId);
}

public sealed record HireRequest(
    string EmploymentType,
    EmployeeCreationData Data,
    IReadOnlyList<string> Documents,
    decimal Salary,
    string WorkSchedule,
    int ProbationPeriodMonths);

public sealed record HireResult(Employee Employee, EmploymentAgreement Agreement);

public sealed class HiringException : Exception
{
    public HiringException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public sealed class EmployeeOnboardingFacade
{
    private readonly IDocumentVerifier _documents;
    private readonly IEmployeeRegistry _registry;
    private readonly IAgreementService _agreements;
    private readonly IAccessService _access;

    public EmployeeOnboardingFacade(
        IDocumentVerifier documents,
        IEmployeeRegistry registry,
        IAgreementService agreements,
        IAccessService access)
    {
        _documents = documents ?? throw new ArgumentNullException(nameof(documents));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _agreements = agreements ?? throw new ArgumentNullException(nameof(agreements));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public HireResult Hire(HireRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        var rollback = new Stack<Action>();
        try
        {
            _documents.Verify(request.Documents);
            Employee employee = _registry.Create(request.EmploymentType, request.Data);
            rollback.Push(() => _registry.Delete(employee));
            EmploymentAgreement agreement = _agreements.Conclude(
                employee, request.Salary, request.WorkSchedule, request.ProbationPeriodMonths);
            rollback.Push(() => _agreements.Cancel(agreement));
            rollback.Push(() => _access.Revoke(employee));
            _access.Grant(employee);
            return new HireResult(employee, agreement);
        }
        catch (Exception ex)
        {
            while (rollback.Count > 0)
                rollback.Pop().Invoke();
            throw new HiringException($"Приём сотрудника не выполнен: {ex.Message}", ex);
        }
    }
}
