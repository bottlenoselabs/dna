// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public struct GameClock
{
    private const int DefaultMaximumMilliseconds = 250;
    private const long StepLength = TimeSpan.TicksPerSecond;

    private long _waiting;

    public GameClock(int stepsPerSecond)
    {
        if (stepsPerSecond < 1)
        {
            Checks.Fail("A GameClock needs at least 1 step per second, and was given {0}."u8, stepsPerSecond);
            stepsPerSecond = 1;
        }

        StepsPerSecond = stepsPerSecond;
    }

    public int StepsPerSecond { get; }

    public readonly float StepSeconds => 1f / Math.Max(StepsPerSecond, 1);

    public long StepCount { get; private set; }

    public readonly TimeSpan Time => new(StepCount * TimeSpan.TicksPerSecond / Math.Max(StepsPerSecond, 1));

    public readonly float StepFraction => (float)((double)_waiting / StepLength);

    public double Speed { get; set; } = 1;

    public bool IsPaused { get; set; }

    public TimeSpan MaximumElapsedTime { get; init; } = TimeSpan.FromMilliseconds(DefaultMaximumMilliseconds);

    public void Advance(TimeSpan elapsedTime)
    {
        if (StepsPerSecond == 0)
        {
            Checks.Fail("A GameClock was used before it was made: use new GameClock(stepsPerSecond)."u8);
            return;
        }

        if (IsPaused)
        {
            return;
        }

        var ticks = Math.Clamp(elapsedTime.Ticks, 0, Math.Max(MaximumElapsedTime.Ticks, 0));
        _waiting += (long)(ticks * StepsPerSecond * Math.Max(Speed, 0));
    }

    public void StepOnce()
    {
        _waiting += StepLength;
    }

    public void DropLateSteps()
    {
        _waiting = Math.Min(_waiting, StepLength);
    }

    public void GoTo(long stepCount)
    {
        StepCount = stepCount;
        _waiting = 0;
    }

    public bool TryStep()
    {
        if (_waiting < StepLength)
        {
            return false;
        }

        _waiting -= StepLength;
        StepCount++;
        return true;
    }
}
