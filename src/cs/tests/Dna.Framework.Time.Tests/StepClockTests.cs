// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class StepClockTests : IDisposable
{
    public StepClockTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void WhenLateStepsAreDropped_ThenOneIsStillTaken()
    {
        var clock = new StepClock(60);
        clock.Advance(TimeSpan.FromMilliseconds(200));

        clock.DropLateSteps();

        Assert.Equal(1, clock.StepFraction);
        Assert.True(clock.TryStep());
        Assert.False(clock.TryStep());
    }

    [Fact]
    public void WhenClocksAdvanceAtDifferentFrameRates_ThenTheyTakeTheSameSteps()
    {
        foreach (var framesPerSecond in new[] { 7, 30, 59, 60, 120, 144, 1000 })
        {
            var clock = new StepClock(60);
            var last = TimeSpan.Zero;
            for (var i = 1; i <= framesPerSecond * 10; i++)
            {
                var now = new TimeSpan(i * TimeSpan.TicksPerSecond / framesPerSecond);
                clock.Advance(now - last);
                last = now;
                _ = TakeSteps(ref clock);
                Assert.InRange(clock.StepFraction, 0, 1);
            }

            Assert.Equal(600, clock.StepCount);
            Assert.Equal(TimeSpan.FromSeconds(10), clock.Time);
        }
    }

    [Fact]
    public void WhenAFrameEndsBetweenTwoSteps_ThenTheClockHasAFraction()
    {
        var clock = new StepClock(20);

        clock.Advance(TimeSpan.FromMilliseconds(75));

        Assert.Equal(0.05f, clock.StepSeconds);
        Assert.Equal(1, TakeSteps(ref clock));
        Assert.Equal(0.5f, clock.StepFraction);
    }

    [Fact]
    public void GivenAPausedClock_WhenItAdvances_ThenItTakesNoStep()
    {
        var clock = new StepClock(60) { IsPaused = true };

        clock.Advance(TimeSpan.FromMilliseconds(100));

        Assert.Equal(0, TakeSteps(ref clock));
    }

    [Fact]
    public void GivenAPausedClock_WhenItIsAskedToStepOnce_ThenItTakesOneStep()
    {
        var clock = new StepClock(60) { IsPaused = true };
        clock.Advance(TimeSpan.FromMilliseconds(100));

        clock.StepOnce();

        Assert.Equal(1, TakeSteps(ref clock));
    }

    [Fact]
    public void GivenAPausedClock_WhenItResumes_ThenItTakesOnlyTheStepsSinceThen()
    {
        var clock = new StepClock(60) { IsPaused = true };
        clock.Advance(TimeSpan.FromMilliseconds(100));

        clock.IsPaused = false;
        clock.Advance(TimeSpan.FromMilliseconds(50));

        Assert.Equal(3, TakeSteps(ref clock));
    }

    [Fact]
    public void WhenAClockGoesToAStep_ThenItsNextStepIsAWholeOneAfterIt()
    {
        var clock = new StepClock(100) { Speed = 2 };
        clock.Advance(TimeSpan.FromMilliseconds(4));

        clock.GoTo(50);

        Assert.Equal(0, clock.StepFraction);
        Assert.Equal(2, clock.Speed);
        clock.Advance(TimeSpan.FromMilliseconds(5));
        Assert.Equal(1, TakeSteps(ref clock));
        Assert.Equal(51, clock.StepCount);
    }

    [Theory]
    [InlineData(0.5, 5)]
    [InlineData(2, 20)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public void GivenAClockWithASpeed_WhenItAdvances_ThenTheSpeedChangesHowManyStepsItTakes(double speed, int expected)
    {
        var clock = new StepClock(100) { Speed = speed };

        clock.Advance(TimeSpan.FromMilliseconds(100));

        Assert.Equal(expected, TakeSteps(ref clock));
    }

    [Fact]
    public void WhenAFrameIsLong_ThenItIsCutShort()
    {
        var clock = new StepClock(60);

        clock.Advance(TimeSpan.FromHours(1));

        Assert.Equal(15, TakeSteps(ref clock));
    }

    [Fact]
    public void GivenAClockWithAMaximumElapsedTime_WhenAFrameIsLonger_ThenItIsCutToThat()
    {
        var patientClock = new StepClock(60) { MaximumElapsedTime = TimeSpan.FromSeconds(2) };

        patientClock.Advance(TimeSpan.FromHours(1));

        Assert.Equal(120, TakeSteps(ref patientClock));
    }

    [Fact]
    public void WhenAClockAdvancesByLessThanZero_ThenItDoesNotGoBack()
    {
        var clock = new StepClock(60);

        clock.Advance(TimeSpan.FromSeconds(-1));

        Assert.Equal(0, TakeSteps(ref clock));
        Assert.Equal(0, clock.StepFraction);
    }

    [Fact]
    public void GivenAClockThatWasNotMade_WhenItAdvances_ThenItIsAProblem()
    {
        var clock = default(StepClock);

        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.False(clock.TryStep());
        Assert.Contains("before it was made", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAClockIsMadeWithoutSteps_ThenItIsAProblemAndItHasOneStepPerSecond()
    {
        var clock = new StepClock(0);

        Assert.Equal(1, clock.StepsPerSecond);
        Assert.Contains("at least 1 step", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    private static int TakeSteps(ref StepClock clock)
    {
        var count = 0;
        while (clock.TryStep())
        {
            count++;
        }

        return count;
    }
}
