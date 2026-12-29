// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WaitForInputTests : IDisposable
{
    private static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(5);

    private const int RoundCount = 1000;

    private static readonly TimeSpan TooLong = TimeSpan.FromSeconds(10);

    private static bool _isAnyWaitTooLong;

    public WaitForInputTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        WaitingGame.IsWaitingInAFrame = false;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void GivenAGameWithoutAWindow_WhenItWaitsForInput_ThenItRunsOn()
    {
        RunGame();

        Assert.Equal(WaitingGame.FrameCount, WaitingGame.RunCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGameWaitsForInputInsideAFrame_ThenACheckFails()
    {
        WaitingGame.IsWaitingInAFrame = true;

        RunGame();

        Assert.Contains(LogMessages.Messages, static message => message.Contains("goes between two frames", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenMacOS_WhenNothingChanges_ThenTheWaitLastsAsLongAsItMay()
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "Only macOS waits for a change.");
        var start = Stopwatch.GetTimestamp();

        Display.WaitForChange(Display.ChangeCount, Longest);

        Assert.True(Stopwatch.GetElapsedTime(start) >= Longest);
    }

    [Fact]
    public void GivenATimeThatHasPassed_WhenTheGameWaits_ThenItDoesNotSleep()
    {
        var changeCount = Display.ChangeCount;

        Display.WaitForChange(changeCount, TimeSpan.FromTicks(-1));

        Assert.Equal(changeCount, Display.ChangeCount);
    }

    [Fact]
    public void GivenAChangeSinceTheFrameBegan_WhenTheGameWaits_ThenItDoesNotSleep()
    {
        var changeCount = Display.ChangeCount;
        Display.AddChange();

        Display.WaitForChange(changeCount, TimeSpan.FromDays(1));

        Assert.NotEqual(changeCount, Display.ChangeCount);
    }

    [Fact]
    public void GivenMacOS_WhenTwoThreadsWaitForEachOthersChanges_ThenEachChangeWakesTheOther()
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "Only macOS waits for a change.");
        _isAnyWaitTooLong = false;
        var firstTurn = Display.ChangeCount;
        var other = new System.Threading.Thread(() => TakeTurns(firstTurn + 1));
        other.Start();

        TakeTurns(firstTurn);

        other.Join();
        Assert.False(_isAnyWaitTooLong);
        Assert.Equal(firstTurn + (2 * RoundCount), Display.ChangeCount);
    }

    private static void TakeTurns(int firstTurn)
    {
        for (var turn = firstTurn; turn < firstTurn + (2 * RoundCount); turn += 2)
        {
            while (Display.ChangeCount != turn)
            {
                var start = Stopwatch.GetTimestamp();
                Display.WaitForChange(turn - 1, TooLong);
                if (Stopwatch.GetElapsedTime(start) >= TooLong)
                {
                    _isAnyWaitTooLong = true;
                    return;
                }
            }

            Display.AddChange();
        }
    }

    private static void RunGame()
    {
        Memory.Shutdown();
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16
        };
        Assert.Equal(0, Game.Run<WaitingGame>(gameOptions));
    }
}
