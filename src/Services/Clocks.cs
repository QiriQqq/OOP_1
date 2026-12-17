public sealed class ManualTimeProvider : ITimeProvider
{
    public DateTime Now { get; private set; }

    public ManualTimeProvider(DateTime now)
    {
        Now = now;
    }

    public void Advance(TimeSpan interval)
    {
        Now = Now.Add(interval);
    }
}
