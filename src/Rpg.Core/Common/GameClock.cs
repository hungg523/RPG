namespace Rpg.Core.Common;

/// <summary>
/// Deterministic accumulated game clock (`00` D-T03, `24` §6).
/// Wall-clock timers are prohibited in core logic.
/// </summary>
public sealed class GameClock
{
    public double ElapsedSeconds { get; private set; }
    public bool IsPaused { get; set; }
    public long TickCount { get; private set; }

    public GameClock(double initialSeconds = 0.0)
    {
        ElapsedSeconds = initialSeconds;
    }

    public void Advance(double deltaSeconds)
    {
        if (IsPaused || deltaSeconds <= 0.0)
        {
            return;
        }

        ElapsedSeconds += deltaSeconds;
        TickCount++;
    }

    public void Restore(double elapsedSeconds, long tickCount = 0)
    {
        ElapsedSeconds = elapsedSeconds;
        TickCount = tickCount;
    }
}
