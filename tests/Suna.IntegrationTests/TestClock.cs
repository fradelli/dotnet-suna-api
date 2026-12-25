namespace Suna.IntegrationTests;

/// <summary>The real time plus what the test advanced.</summary>
public sealed class TestClock : TimeProvider
{
    private TimeSpan _advanced;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _advanced;

    public void Advance(TimeSpan time) => _advanced += time;
}
