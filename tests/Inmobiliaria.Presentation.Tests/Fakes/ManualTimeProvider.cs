namespace Inmobiliaria.Presentation.Tests.Fakes;

/// <summary>
/// A clock that moves only when the test moves it, so a wait is tested without sleeping. Like Windows, it keeps two
/// clocks: the wall clock a person can change, and the elapsed-time counter only real time moves.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 11, 13, 19, 30, 0, TimeSpan.FromHours(-3));
    private long _ticks;

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    /// <summary>Real time passing: both clocks move.</summary>
    public void Advance(TimeSpan by)
    {
        _now += by;
        _ticks += by.Ticks;
    }

    /// <summary>Someone changing the Windows clock: only the wall clock moves.</summary>
    public void ChangeWallClock(TimeSpan by) => _now += by;
}
