namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>A clock that only moves when a test says so.</summary>
/// <param name="now">What time it is.</param>
/// <param name="ahead">How far the local time is ahead of UTC.</param>
internal sealed class FakeTime(DateTimeOffset now, TimeSpan ahead = default) : TimeProvider
{
    private DateTimeOffset _now = now;

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", ahead, "Test", "Test");

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
