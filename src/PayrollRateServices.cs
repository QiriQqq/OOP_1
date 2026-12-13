public interface IPayrollRateService
{
    IPayrollSettings GetSettings();
}

public interface IPayrollJournal
{
    void Write(string message);
}

public sealed class PayrollDirectoryUnavailableException : Exception
{
    public PayrollDirectoryUnavailableException(string message) : base(message)
    {
    }
}

public sealed class InMemoryPayrollJournal : IPayrollJournal
{
    private readonly List<string> _entries = new();

    public IReadOnlyList<string> Entries => _entries.ToArray();

    public void Write(string message)
    {
        _entries.Add(message);
    }
}

public sealed class InMemoryPayrollRateDirectory : IPayrollRateService
{
    private readonly IPayrollSettings _settings;
    private int _failuresLeft;

    public int RequestCount { get; private set; }

    public InMemoryPayrollRateDirectory(IPayrollSettings settings, int failuresBeforeSuccess = 0)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        if (failuresBeforeSuccess < 0)
            throw new ArgumentOutOfRangeException(nameof(failuresBeforeSuccess));
        _failuresLeft = failuresBeforeSuccess;
    }

    public IPayrollSettings GetSettings()
    {
        RequestCount++;
        if (_failuresLeft > 0)
        {
            _failuresLeft--;
            throw new PayrollDirectoryUnavailableException("Справочник налоговых ставок недоступен");
        }
        return _settings;
    }
}

public sealed class LoggingPayrollRateService : IPayrollRateService
{
    private readonly IPayrollRateService _inner;
    private readonly IPayrollJournal _journal;

    public LoggingPayrollRateService(IPayrollRateService inner, IPayrollJournal journal)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
    }

    public IPayrollSettings GetSettings()
    {
        try
        {
            IPayrollSettings settings = _inner.GetSettings();
            _journal.Write($"Ставки получены: подоходный налог {settings.IncomeTaxRate:0.00}, " +
                           $"социальный взнос {settings.SocialContributionRate:0.00}");
            return settings;
        }
        catch (Exception ex)
        {
            _journal.Write($"Ставки не получены: {ex.Message}");
            throw;
        }
    }
}

public sealed class CachingPayrollRateService : IPayrollRateService
{
    private readonly IPayrollRateService _inner;
    private readonly ITimeProvider _timeProvider;
    private readonly TimeSpan _lifetime;
    private IPayrollSettings? _cached;
    private DateTime _loadedAt;

    public CachingPayrollRateService(IPayrollRateService inner, ITimeProvider timeProvider, TimeSpan lifetime)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        if (lifetime <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Срок годности кеша должен быть больше нуля");
        _lifetime = lifetime;
    }

    public IPayrollSettings GetSettings()
    {
        DateTime now = _timeProvider.Now;
        if (_cached == null || now - _loadedAt >= _lifetime)
        {
            _cached = _inner.GetSettings();
            _loadedAt = now;
        }
        return _cached;
    }

    public void Invalidate()
    {
        _cached = null;
    }
}

public sealed class RetryingPayrollRateService : IPayrollRateService
{
    private readonly IPayrollRateService _inner;
    private readonly int _maxAttempts;

    public RetryingPayrollRateService(IPayrollRateService inner, int maxAttempts)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        if (maxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), "Число попыток должно быть не меньше 1");
        _maxAttempts = maxAttempts;
    }

    public IPayrollSettings GetSettings()
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return _inner.GetSettings();
            }
            catch (PayrollDirectoryUnavailableException) when (attempt < _maxAttempts)
            {
            }
        }
    }
}

public sealed class PayrollService
{
    private readonly IPayrollRateService _rates;

    public PayrollService(IPayrollRateService rates)
    {
        _rates = rates ?? throw new ArgumentNullException(nameof(rates));
    }

    public PayrollCalculation Calculate(Employee employee)
    {
        if (employee == null)
            throw new ArgumentNullException(nameof(employee));

        var calculator = new PayrollCalculator(_rates.GetSettings());        
        return calculator.Calculate(Convert.ToDecimal(employee.CalculatePayment()));
    }
}
