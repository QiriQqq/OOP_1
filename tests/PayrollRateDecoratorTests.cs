using NSubstitute;
using Xunit;

public class PayrollRateDecoratorTests
{
    private static readonly DateTime Start = new DateTime(2026, 12, 4, 9, 0, 0);

    [Fact]
    public void Retrying_repeats_request_until_directory_responds()
    {
        var settings = new FixedPayrollSettings(0.13m, 0.03m);
        var directory = new InMemoryPayrollRateDirectory(settings, 2);
        var service = new RetryingPayrollRateService(directory, 3);

        Assert.Same(settings, service.GetSettings());
        Assert.Equal(3, directory.RequestCount);
    }

    [Fact]
    public void Retrying_gives_up_after_max_attempts()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m), 5);
        var service = new RetryingPayrollRateService(directory, 3);

        Assert.Throws<PayrollDirectoryUnavailableException>(() => service.GetSettings());
        Assert.Equal(3, directory.RequestCount);
    }

    [Fact]
    public void Retrying_does_not_repeat_other_failures()
    {
        var inner = Substitute.For<IPayrollRateService>();
        inner.When(x => x.GetSettings()).Do(_ => throw new InvalidOperationException());
        var service = new RetryingPayrollRateService(inner, 3);

        Assert.Throws<InvalidOperationException>(() => service.GetSettings());
        inner.Received(1).GetSettings();
    }

    [Fact]
    public void Retrying_rejects_zero_attempts()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));

        Assert.Throws<ArgumentOutOfRangeException>(() => new RetryingPayrollRateService(directory, 0));
    }

    [Fact]
    public void Caching_loads_rates_once_within_lifetime()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));
        var clock = new ManualTimeProvider(Start);
        var service = new CachingPayrollRateService(directory, clock, TimeSpan.FromMinutes(10));

        service.GetSettings();
        clock.Advance(TimeSpan.FromMinutes(9));
        service.GetSettings();

        Assert.Equal(1, directory.RequestCount);
    }

    [Fact]
    public void Caching_loads_rates_again_after_lifetime_expires()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));
        var clock = new ManualTimeProvider(Start);
        var service = new CachingPayrollRateService(directory, clock, TimeSpan.FromMinutes(10));

        service.GetSettings();
        clock.Advance(TimeSpan.FromMinutes(10));
        service.GetSettings();

        Assert.Equal(2, directory.RequestCount);
    }

    [Fact]
    public void Caching_loads_rates_again_after_invalidation()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));
        var service = new CachingPayrollRateService(directory, new ManualTimeProvider(Start), TimeSpan.FromMinutes(10));

        service.GetSettings();
        service.Invalidate();
        service.GetSettings();

        Assert.Equal(2, directory.RequestCount);
    }

    [Fact]
    public void Caching_rejects_non_positive_lifetime()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CachingPayrollRateService(directory, new ManualTimeProvider(Start), TimeSpan.Zero));
    }

    [Fact]
    public void Logging_writes_journal_entry_for_received_rates()
    {
        var journal = new InMemoryPayrollJournal();
        var service = new LoggingPayrollRateService(
            new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m)), journal);

        service.GetSettings();

        Assert.Single(journal.Entries);
        Assert.Contains("Ставки получены", journal.Entries[0]);
    }

    [Fact]
    public void Logging_writes_failure_and_rethrows()
    {
        var journal = new InMemoryPayrollJournal();
        var service = new LoggingPayrollRateService(
            new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m), 1), journal);

        Assert.Throws<PayrollDirectoryUnavailableException>(() => service.GetSettings());

        Assert.Single(journal.Entries);
        Assert.Contains("Ставки не получены", journal.Entries[0]);
    }

    [Fact]
    public void Logging_outside_cache_journals_every_request()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));
        var journal = new InMemoryPayrollJournal();
        IPayrollRateService service =
            new LoggingPayrollRateService(
                new CachingPayrollRateService(directory, new ManualTimeProvider(Start), TimeSpan.FromMinutes(10)),
                journal);

        service.GetSettings();
        service.GetSettings();

        Assert.Equal(2, journal.Entries.Count);
        Assert.Equal(1, directory.RequestCount);
    }

    [Fact]
    public void Logging_inside_cache_journals_only_cache_misses()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m));
        var journal = new InMemoryPayrollJournal();
        IPayrollRateService service =
            new CachingPayrollRateService(
                new LoggingPayrollRateService(directory, journal),
                new ManualTimeProvider(Start), TimeSpan.FromMinutes(10));

        service.GetSettings();
        service.GetSettings();

        Assert.Single(journal.Entries);
        Assert.Equal(1, directory.RequestCount);
    }

    [Fact]
    public void Retrying_outside_logging_journals_every_failed_attempt()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m), 2);
        var journal = new InMemoryPayrollJournal();
        IPayrollRateService service =
            new RetryingPayrollRateService(new LoggingPayrollRateService(directory, journal), 3);

        service.GetSettings();

        Assert.Equal(3, journal.Entries.Count);
    }

    [Fact]
    public void Retrying_inside_logging_journals_only_final_outcome()
    {
        var directory = new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.13m, 0.03m), 2);
        var journal = new InMemoryPayrollJournal();
        IPayrollRateService service =
            new LoggingPayrollRateService(new RetryingPayrollRateService(directory, 3), journal);

        service.GetSettings();

        Assert.Single(journal.Entries);
    }

    [Fact]
    public void Payroll_service_calculates_through_decorated_rates()
    {
        var settings = new FixedPayrollSettings(0.10m, 0.05m);
        var directory = new InMemoryPayrollRateDirectory(settings, 1);
        var service = new PayrollService(
            new CachingPayrollRateService(
                new RetryingPayrollRateService(directory, 2),
                new ManualTimeProvider(Start), TimeSpan.FromMinutes(10)));

        PayrollCalculation first = service.Calculate(TestData.Salaried(60000));
        PayrollCalculation second = service.Calculate(TestData.Salaried(60000));

        Assert.Equal(60000m, first.GrossPayment);
        Assert.Equal(51000m, first.NetPayment);
        Assert.Equal(first, second);
        Assert.Equal(2, directory.RequestCount);
    }

    [Fact]
    public void Payroll_service_rejects_null_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => new PayrollService(null!));
        var service = new PayrollService(new InMemoryPayrollRateDirectory(new FixedPayrollSettings(0.1m, 0.1m)));
        Assert.Throws<ArgumentNullException>(() => service.Calculate(null!));
    }
}
