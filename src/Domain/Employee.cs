public abstract class Employee
{
    private static int _employeesCreated = 0;
    private static int _nextId = 1;

    private readonly int _id;
    private readonly string _fullName;
    private int _hoursPerWeek;
    private Position _position;
    private Grade _grade;
    private WorkFormat _workFormat;
    private Contract _contract;
    private IBonusPolicy _bonusPolicy;
    private EmployeeState _state;

    public static int GetEmployeesCreated() => _employeesCreated;

    protected Employee(
        string fullName, Position position, Grade grade,
        WorkFormat workFormat, int hoursPerWeek, DateTime hireDate,
        string employmentType, double hourlyRate, IBonusPolicy bonusPolicy,
        EmployeeState? state = null, Action? extraValidation = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("ФИО не может быть пустым");
        CheckHours(hoursPerWeek);
        CheckNotNull(position, nameof(position));
        CheckNotNull(grade, nameof(grade));
        CheckNotNull(workFormat, nameof(workFormat));
        CheckNotNull(bonusPolicy, nameof(bonusPolicy));
        extraValidation?.Invoke();
        Contract newContract = new Contract(hireDate, employmentType, hourlyRate);
        _id = _nextId++;
        _fullName = fullName;
        _hoursPerWeek = hoursPerWeek;
        _position = position;
        _grade = grade;
        _workFormat = workFormat;
        _contract = newContract;
        _bonusPolicy = bonusPolicy;
        _state = state ?? new StaffState();
        _employeesCreated++;
    }

    public int Id => _id;
    public string FullName => _fullName;
    public int HoursPerWeek => _hoursPerWeek;
    public Position Position => _position;
    public Grade Grade => _grade;
    public WorkFormat WorkFormat => _workFormat;
    public double HourlyRate => _contract.HourlyRate;
    public DateTime HireDate => _contract.HireDate;
    public EmployeeState State => _state;
    public double BasePayment => CalculateBasePayment();
    public event EventHandler<EmployeeChangedEventArgs>? DomainChanged;
    protected void PublishChange(string type, double oldValue, double newValue)
    {
        var args = new EmployeeChangedEventArgs(Id, FullName, type, oldValue, newValue, DateTime.UtcNow);
        var handlers = DomainChanged?.GetInvocationList();
        if (handlers == null) return;
        foreach (EventHandler<EmployeeChangedEventArgs> handler in handlers) { try { handler(this, args); } catch (Exception ex) { System.Diagnostics.Trace.TraceError($"Ошибка подписчика: {ex}"); } }
    }

    public double CalculatePayment(IBonusPolicy? departmentPolicy = null)
    {
        return PaymentFromBase(CalculateBasePayment(), departmentPolicy);
    }

    protected double PaymentFromBase(double basePayment, IBonusPolicy? departmentPolicy) =>
        basePayment + _state.CalculateBonus(departmentPolicy ?? _bonusPolicy, basePayment);

    public void Hire() => ChangeState(_state.Hire());
    public void CompleteProbation() => ChangeState(_state.CompleteProbation());
    public void GoOnLeave() => ChangeState(_state.GoOnLeave());
    public void ReturnFromLeave() => ChangeState(_state.ReturnFromLeave());
    public void Dismiss() => ChangeState(_state.Dismiss());
    private void ChangeState(EmployeeState state) { _state = state; PublishChange("Изменение статуса", 0, 0); }

    internal void RestoreState(EmployeeState state)
    {
        CheckNotNull(state, nameof(state));
        ChangeState(state);
    }

    internal void EnsureEmployed()
    {
        if (!_state.IsEmployed)
            throw new InvalidOperationException(
                $"Кадровая операция недоступна для сотрудника в статусе «{_state.Name}»");
    }

    protected abstract double CalculateBasePayment();
    protected abstract string PaymentKind { get; }

    public void SetBonusPolicy(IBonusPolicy newPolicy)
    {
        CheckNotNull(newPolicy, nameof(newPolicy));
        double previous = CalculatePayment();
        _bonusPolicy = newPolicy;
        PublishChange("Изменение схемы премирования", previous, CalculatePayment());
    }

    public void ChangeGrade(Grade newGrade)
    {
        CheckNotNull(newGrade, nameof(newGrade));
        _grade = newGrade;
        PublishChange("Изменение грейда", 0, 0);
    }

    public void ChangeWorkFormat(WorkFormat newFormat)
    {
        CheckNotNull(newFormat, nameof(newFormat));
        _workFormat = newFormat;
        PublishChange("Изменение формата работы", 0, 0);
    }

    public void ChangeHoursPerWeek(int newHours)
    {
        CheckHours(newHours);
        double previous = _hoursPerWeek;
        _hoursPerWeek = newHours;
        PublishChange("Изменение графика", previous, newHours);
    }

    public void RenewContract(double newHourlyRate)
    {
        double previous = _contract.HourlyRate;
        _contract = _contract.WithNewRate(newHourlyRate);
        PublishChange("Изменение часовой ставки", previous, newHourlyRate);
    }

    public sealed override string ToString()
    {
        return $"[{_id}] {_fullName}, {_position}, {_grade}, {_workFormat}, {PaymentKind}, " +
               $"{_hoursPerWeek} ч/нед, {_contract}";
    }

    private static void CheckHours(int hours)
    {
        if (hours < 1 || hours > 60)
            throw new ArgumentException("Часов в неделю должно быть от 1 до 60 включительно");
    }

    private static void CheckNotNull(object? value, string paramName)
    {
        if (value == null)
            throw new ArgumentNullException(paramName, $"{paramName} не может быть null");
    }
}
