// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Runtime.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class GameRunFunctionsTests
{
    private const string WaitForSignal = "trap 'exit 130' INT\ni=0\nwhile [ $i -lt 1000000 ]; do i=$((i+1)); done\n";

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    [Fact]
    public void WhenAGameIsStarted_ThenItIsCookedAndBuiltAndPlayed()
    {
        using var game = new FakeGame(string.Empty, string.Empty, string.Empty);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal([game.FolderPath], game.GetArguments("cook"));
        Assert.Equal([Encoding.UTF8.GetString(game.Project)], game.GetArguments("build"));
        Assert.Equal([string.Empty], game.GetArguments("play"));
        Assert.True(run.Result.IsEmpty);
        run.Destroy();
    }

    [Fact]
    public void WhenAGameIsStartedWithoutAWindow_ThenItPlaysSomeFramesAndItsEndIsShown()
    {
        using var game = new FakeGame(string.Empty, string.Empty, string.Empty);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            false);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["--no-window", "--frame-count", "600", "--frame-time", "0.0166667"], game.GetArguments("play"));
        Assert.Equal("Fake played 600 frames without a window, and ended without an error.", GetResult(run));
        run.Destroy();
    }

    [Theory]
    [InlineData("exit 1", "", "", "build", "Fake's assets couldn't be cooked. The errors are in DNA Studio's terminal.")]
    [InlineData("", "echo; exit 1", "", "play", "Fake couldn't be built. The errors are in DNA Studio's terminal.")]
    [InlineData("", "", "exit 3", "", "Fake ended with the exit code 3. Its messages are in DNA Studio's terminal.")]
    public void WhenAStepFails_ThenTheNextIsNotStartedAndTheProblemIsShown(
        string cook,
        string build,
        string play,
        string next,
        string problem)
    {
        using var game = new FakeGame(cook, build, play);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.False(game.HasStarted(next));
        Assert.Equal(problem, GetResult(run));
        run.Destroy();
    }

    [Theory]
    [InlineData("cook", "build")]
    [InlineData("build", "play")]
    [InlineData("play", "")]
    public void GivenAStepIsRunning_WhenTheGameIsStopped_ThenItEndsAndTheNextIsNotStarted(string step, string next)
    {
        using var game = new FakeGame(
            step == "cook" ? WaitForSignal : string.Empty,
            step == "build" ? WaitForSignal : string.Empty,
            step == "play" ? WaitForSignal : string.Empty);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilStarted(ref run, game, step);

        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);

        Assert.False(game.HasStarted(next));
        Assert.Equal("Fake was stopped.", GetResult(run));
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatWasStopped_WhenItIsStartedAgain_ThenItPlays()
    {
        using var game = new FakeGame(string.Empty, string.Empty, string.Empty);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.True(game.HasStarted("play"));
        Assert.True(run.Result.IsEmpty);
        run.Destroy();
    }

    [Fact]
    public void GivenAGameIsRunning_WhenAnotherIsStarted_ThenTheFirstGoesOn()
    {
        using var game = new FakeGame(WaitForSignal, string.Empty, string.Empty);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);

        GameRunFunctions.Start(
            ref run,
            "/other/Games.Other.csproj"u8,
            false);

        Assert.Equal(game.Project, run.Project.AsUtf8().ToArray());
        Assert.True(run.HasWindow);
        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);
        run.Destroy();
    }

    [Fact]
    public void GivenAProgramThatIsNotThere_WhenAGameIsStarted_ThenTheProblemIsShown()
    {
        using var game = new FakeGame(string.Empty, string.Empty, string.Empty);
        var run = Create(game);
        SetText(ref run.CookCommand, "dna-no-such-program"u8);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);

        Assert.False(run.IsRunning);
        Assert.Contains("dna-no-such-program", GetResult(run), StringComparison.Ordinal);
        run.Destroy();
    }

    [Fact]
    public unsafe void GivenAReplay_WhenAGameIsStarted_ThenItIsNot()
    {
        using var game = new FakeGame(string.Empty, string.Empty, string.Empty);
        var run = Create(game);
        _ = Game.IsReplaying;
        ref var state = ref *Memory.GetSharedState<GameSharedState>("Game"u8, out _);
        state.IsReplaying = true;

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        state.IsReplaying = false;

        Assert.False(run.IsRunning);
        Assert.Equal("A replay doesn't start games.", GetResult(run));
        run.Destroy();
    }

    private static GameRun Create(FakeGame game)
    {
        TestMemory.InitializeShared();
        var run = GameRun.Create();
        SetText(ref run.CookCommand, game.CookCommand);
        SetText(ref run.BuildCommand, game.BuildCommand);
        return run;
    }

    private static void SetText(ref MemoryBlock block, ReadOnlySpan<byte> text)
    {
        Memory.Allocator.Free(block);
        block = Memory.Allocator.Allocate<byte>(text.Length);
        text.CopyTo(block.Bytes);
    }

    private static string GetResult(in GameRun run)
    {
        return Encoding.UTF8.GetString(run.Result.AsUtf8());
    }

    private static void UpdateUntilStarted(
        ref GameRun run,
        FakeGame game,
        string step)
    {
        var start = Stopwatch.GetTimestamp();
        while (!game.HasStarted(step))
        {
            Update(ref run, start);
        }
    }

    private static void UpdateUntilItEnds(ref GameRun run)
    {
        var start = Stopwatch.GetTimestamp();
        while (run.IsRunning)
        {
            Update(ref run, start);
        }
    }

    private static void Update(ref GameRun run, long start)
    {
        Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
        GameRunFunctions.Update(ref run);
        System.Threading.Thread.Sleep(1);
    }
}
