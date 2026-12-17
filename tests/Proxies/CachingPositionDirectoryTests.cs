using Xunit;

public class CachingPositionDirectoryTests
{
    private static readonly DateTime Start = new DateTime(2026, 12, 4, 9, 0, 0);

    private static InMemoryPositionDirectory CreateSource()
    {
        return new InMemoryPositionDirectory(new[] { new Position("Инженер"), new Position("Аналитик") });
    }

    [Fact]
    public void Repeated_access_within_lifetime_does_not_reload()
    {
        var source = CreateSource();
        var clock = new ManualTimeProvider(Start);
        var directory = new CachingPositionDirectory(source, clock, TimeSpan.FromMinutes(10));

        directory.GetAll();
        clock.Advance(TimeSpan.FromMinutes(9));
        IReadOnlyList<Position> positions = directory.GetAll();

        Assert.Equal(2, positions.Count);
        Assert.Equal(1, source.LoadCount);
    }

    [Fact]
    public void Access_after_lifetime_reloads_from_source()
    {
        var source = CreateSource();
        var clock = new ManualTimeProvider(Start);
        var directory = new CachingPositionDirectory(source, clock, TimeSpan.FromMinutes(10));

        directory.GetAll();
        clock.Advance(TimeSpan.FromMinutes(10));
        directory.GetAll();

        Assert.Equal(2, source.LoadCount);
    }

    [Fact]
    public void Invalidation_forces_reload()
    {
        var source = CreateSource();
        var directory = new CachingPositionDirectory(source, new ManualTimeProvider(Start), TimeSpan.FromMinutes(10));

        directory.GetAll();
        directory.Invalidate();
        directory.GetAll();

        Assert.Equal(2, source.LoadCount);
    }

    [Fact]
    public void Ten_requests_cost_ten_loads_without_cache_and_one_with_cache()
    {
        var uncached = CreateSource();
        var cachedSource = CreateSource();
        var cached = new CachingPositionDirectory(cachedSource, new ManualTimeProvider(Start), TimeSpan.FromMinutes(10));

        for (int request = 0; request < 10; request++)
        {
            uncached.GetAll();
            cached.GetAll();
        }

        Assert.Equal(10, uncached.LoadCount);
        Assert.Equal(1, cachedSource.LoadCount);
    }

    [Fact]
    public void Cache_rejects_non_positive_lifetime()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CachingPositionDirectory(CreateSource(), new ManualTimeProvider(Start), TimeSpan.Zero));
    }

    [Fact]
    public void Cache_rejects_null_dependencies()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CachingPositionDirectory(null!, new ManualTimeProvider(Start), TimeSpan.FromMinutes(1)));
        Assert.Throws<ArgumentNullException>(() =>
            new CachingPositionDirectory(CreateSource(), null!, TimeSpan.FromMinutes(1)));
    }
}
