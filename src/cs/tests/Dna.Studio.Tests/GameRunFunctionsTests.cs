// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
[CollectionDefinition(nameof(AppSharedState), DisableParallelization = true)]
public sealed class GameRunFunctionsTests : IDisposable
{
    private const string WaitForSignal = "trap ': > stopped; exit 0' INT\n: > waiting\ni=0\nwhile [ $i -lt 1000000 ]; do i=$((i+1)); done\n";

    private const string WaitForSecondSignal = "trap 'if [ -e stopping ]; then : > stopped; exit 130; fi; : > stopping' INT\n: > waiting\ni=0\nwhile [ $i -lt 1000000 ]; do i=$((i+1)); done\n";

    private const string AnswerRequests = "state=playing\nwhile read line; do\ncase $line in\npause|step) state=paused;;\nresume) state=playing;;\nesac\nprintf '\\nclock %s 7 116\\n' $state\ndone\n";

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    public GameRunFunctionsTests()
    {
        TestMemory.InitializeShared();
        Assert.False(File.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    public void Dispose()
    {
        PlayerDataFolder.Delete();
    }

    [Fact]
    public void WhenAGameIsStarted_ThenItsAssetsAreCookedAndItIsBuiltAndPlayed()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal([string.Empty], game.GetArguments("assetyard"));
        Assert.Equal([game.FolderPath], game.GetArguments("cook"));
        Assert.Equal([Encoding.UTF8.GetString(game.Project)], game.GetArguments("build"));
        Assert.Equal(["--studio"], game.GetArguments("play"));
        Assert.True(run.Result.IsEmpty);
        Assert.False(run.Program.IsAlive);
        run.Destroy();
    }

    [Fact]
    public void GivenAListOfSnapshots_WhenAGameIsStarted_ThenTheyAreOfAnEarlierRun()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);

        var isOfEarlierRun = run.Snapshots.IsOfEarlierRun;
        UpdateUntilItEnds(ref run);
        run.Destroy();
        Assert.True(isOfEarlierRun);
    }

    [Theory]
    [InlineData(true, "--studio --studio-view")]
    [InlineData(false, "--studio")]
    public void GivenAGameIsShownInStudioOrNot_WhenItIsStarted_ThenItIsToldSo(bool isShownInStudio, string arguments)
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError || !GpuSharedTextures.IsSupported, "Textures are only shared between programs on a Mac with Metal.");
        var run = Create(game);
        run.IsShownInStudio = isShownInStudio;
        run.ViewPixels = new Vector2(16, 9);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        var isViewAlive = run.View.IsAlive;
        var isStillLent = !GpuSharedTextures.OpenLent(out var lent).IsError;
        lent.Destroy();
        run.Destroy();
        Gpu.Shutdown();

        Assert.Equal(arguments.Split(' '), game.GetArguments("play"));
        Assert.False(isViewAlive);
        Assert.False(isStillLent);
    }

    [Fact]
    public void GivenAGameToShowInStudio_WhenItsProgramCanNotBeStarted_ThenItsTexturesAreFreed()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            "rm play",
            string.Empty);
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError || !GpuSharedTextures.IsSupported, "Textures are only shared between programs on a Mac with Metal.");
        var run = Create(game);
        run.IsShownInStudio = true;
        run.ViewPixels = new Vector2(16, 9);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);
        var isViewAlive = run.View.IsAlive;
        run.Destroy();
        Gpu.Shutdown();

        Assert.False(isViewAlive);
        Assert.False(game.HasStarted("play"));
    }

    [Fact]
    public void GivenTexturesThatCanNotBeShared_WhenAGameToShowInStudioIsStarted_ThenItOpensItsOwnWindow()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        run.IsShownInStudio = true;

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["--studio"], game.GetArguments("play"));
        run.Destroy();
    }

    [Fact]
    public void WhenAGameIsStartedWithoutAWindow_ThenItPlaysSomeFramesAndItsEndIsShown()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            false);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["--studio", "--no-window", "--frame-count", "600", "--frame-time", "0.0166667"], game.GetArguments("play"));
        Assert.Equal("Fake played 600 frames without a window, and ended without an error.", GetResult(run));
        run.Destroy();
    }

    [Theory]
    [InlineData("exit 1", "", "", "", "cook", "Assetyard, which cooks a game's assets, couldn't be built. The errors are in Diagnostics.")]
    [InlineData("", "exit 1", "", "", "build", "Fake's assets couldn't be cooked. The errors are in Diagnostics.")]
    [InlineData("", "", "echo; exit 1", "", "play", "Fake couldn't be built. The errors are in Diagnostics.")]
    [InlineData("", "", "", "exit 3", "", "Fake ended with the exit code 3. Its messages are in Diagnostics.")]
    public void WhenAStepFails_ThenTheNextIsNotStartedAndTheProblemIsShown(
        string assetyard,
        string cook,
        string build,
        string play,
        string next,
        string problem)
    {
        using var game = new FakeGame(
            assetyard,
            cook,
            build,
            play);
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
    [InlineData("assetyard", "cook")]
    [InlineData("cook", "build")]
    [InlineData("build", "play")]
    [InlineData("play", "")]
    public void GivenAStepIsRunning_WhenTheGameIsStopped_ThenItEndsAndTheNextIsNotStarted(string step, string next)
    {
        using var game = new FakeGame(
            step == "assetyard" ? WaitForSignal : string.Empty,
            step == "cook" ? WaitForSignal : string.Empty,
            step == "build" ? WaitForSignal : string.Empty,
            step == "play" ? WaitForSignal : string.Empty);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilFile(
            ref run,
            game,
            "waiting");

        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);

        Assert.True(game.HasFile("stopped"));
        Assert.False(game.HasStarted(next));
        Assert.Equal("Fake was stopped.", GetResult(run));
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatIgnoredStop_WhenItIsStoppedAgain_ThenItEnds()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            WaitForSecondSignal);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilFile(
            ref run,
            game,
            "waiting");
        GameRunFunctions.Stop(ref run);
        UpdateUntilFile(
            ref run,
            game,
            "stopping");

        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);

        Assert.True(game.HasFile("stopped"));
        Assert.Equal("Fake was stopped.", GetResult(run));
        run.Destroy();
    }

    [Fact]
    public void GivenAGameIsRunning_WhenItsRunIsDestroyed_ThenTheProgramIsStopped()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            WaitForSignal);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilFile(
            ref run,
            game,
            "waiting");

        run.Destroy();

        UpdateUntilFile(
            ref run,
            game,
            "stopped");
    }

    [Fact]
    public void GivenAGameThatWasStopped_WhenItIsStartedAgain_ThenItPlays()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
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
        using var game = new FakeGame(
            WaitForSignal,
            string.Empty,
            string.Empty,
            string.Empty);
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
        Assert.Equal(GameRunKind.Playing, run.Kind);
        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);
        run.Destroy();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenAProgramThatIsNotThere_WhenAGameIsStarted_ThenTheRunEndsAndTheProblemIsShown(bool isFirstStep)
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        SetText(ref isFirstStep ? ref run.BuildAssetyardCommand : ref run.CookCommand, "dna-no-such-program"u8);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Contains("dna-no-such-program", GetResult(run), StringComparison.Ordinal);
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatPlayed_WhenAnotherIsStarted_ThenOnlyTheOtherIsCookedAndPlayed()
    {
        using var first = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        using var second = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(first);
        GameRunFunctions.Start(
            ref run,
            first.Project,
            true);
        UpdateUntilItEnds(ref run);
        SetCommands(ref run, second);

        GameRunFunctions.Start(
            ref run,
            second.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal([second.FolderPath], second.GetArguments("cook"));
        Assert.Equal(["--studio"], second.GetArguments("play"));
        run.Destroy();
    }

    [Fact]
    public void WhenARunIsCreated_ThenItHasTheCommandsThatTheBuildWrote()
    {
        var run = GameRun.Create();

        Assert.True(run.Games.Bytes.IndexOf("Games.ArenaOS.csproj"u8) >= 0);
        Assert.True(run.BuildAssetyardCommand.Bytes.IndexOf("Assetyard.csproj"u8) >= 0);
        Assert.True(run.CookCommand.Bytes.IndexOf("\ncook"u8) >= 0);
        Assert.True(run.BuildCommand.Bytes.IndexOf("-getProperty:RunCommand"u8) >= 0);
        run.Destroy();
    }

    [Fact]
    public void WhenAGameIsRecorded_ThenItPlaysWithANewFileInItsRecordings()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);

        GameRunFunctions.Record(ref run, game.Project);
        UpdateUntilItEnds(ref run);

        var arguments = game.GetArguments("play");
        Assert.Equal(["--studio", "--record-input"], arguments[..^1]);
        Assert.Equal(Path.Combine(game.FolderPath, "recordings"), Path.GetDirectoryName(arguments[^1]));
        Assert.True(Directory.Exists(Path.GetDirectoryName(arguments[^1])));
        var name = Path.GetFileName(arguments[^1]);
        Assert.Matches("^20[0-9]{2}-[0-9]{2}-[0-9]{2}_[0-9]{2}-[0-9]{2}-[0-9]{2}[.]recording$", name);
        Assert.Equal($"Fake was recorded as {name}.", GetResult(run));
        run.Destroy();
    }

    [Theory]
    [InlineData("", "Fake replayed bug.recording, and ended without an error.")]
    [InlineData("exit 1", "The replay of Fake stopped early, with the exit code 1. Diagnostics says why.")]
    public void WhenAGameIsReplayed_ThenItPlaysTheRecordingAndItsEndIsShown(string play, string result)
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            play);
        var run = Create(game);

        GameRunFunctions.Replay(
            ref run,
            game.Project,
            "bug.recording"u8);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["--studio", "--replay-input", Path.Combine(game.FolderPath, "recordings", "bug.recording")], game.GetArguments("play"));
        Assert.Equal(result, GetResult(run));
        run.Destroy();
    }

    [Fact]
    public void GivenAFileInThePlaceOfTheRecordings_WhenAGameIsRecorded_ThenItIsNotStarted()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        System.IO.File.WriteAllText(Path.Combine(game.FolderPath, "recordings"), string.Empty);
        var run = Create(game);

        GameRunFunctions.Record(ref run, game.Project);

        Assert.False(run.IsRunning);
        Assert.Contains("couldn't be created", GetResult(run), StringComparison.Ordinal);
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatWasRecorded_WhenItIsRecordedAgain_ThenThePathIsOnlyTheNewOne()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        GameRunFunctions.Record(ref run, game.Project);
        UpdateUntilItEnds(ref run);

        GameRunFunctions.Record(ref run, game.Project);
        UpdateUntilItEnds(ref run);

        Assert.StartsWith("Fake was recorded as", GetResult(run), StringComparison.Ordinal);
        Assert.Equal(Path.Combine(game.FolderPath, "recordings"), Path.GetDirectoryName(game.GetArguments("play")[^1]));
        run.Destroy();
    }

    [Fact]
    public void GivenAReplayedRecording_WhenAnotherIsReplayed_ThenOnlyItsPathIsGiven()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        GameRunFunctions.Replay(
            ref run,
            game.Project,
            "first.recording"u8);
        UpdateUntilItEnds(ref run);

        GameRunFunctions.Replay(
            ref run,
            game.Project,
            "second.txt"u8);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["--studio", "--replay-input", Path.Combine(game.FolderPath, "recordings", "second.txt")], game.GetArguments("play"));
        run.Destroy();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public unsafe void GivenAReplay_WhenAGameIsRecordedOrReplayed_ThenItIsNotStarted(bool isRecorded)
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        _ = App.IsReplaying;
        ref var state = ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
        state.IsReplaying = true;

        if (isRecorded)
        {
            GameRunFunctions.Record(ref run, game.Project);
        }
        else
        {
            GameRunFunctions.Replay(
                ref run,
                game.Project,
                "bug.recording"u8);
        }

        state.IsReplaying = false;

        Assert.False(run.IsRunning);
        Assert.False(Directory.Exists(Path.Combine(game.FolderPath, "recordings")));
        Assert.Equal("A replay doesn't start games.", GetResult(run));
        run.Destroy();
    }

    [Theory]
    [InlineData(false, (int)GameRunKind.Playing)]
    [InlineData(true, (int)GameRunKind.Recording)]
    public void GivenRecordIsOnOrOff_WhenTheChosenGameIsPlayed_ThenItIsRecordedOnlyIfItIsOn(bool isPlayRecorded, int kind)
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var workspace = new Workspace
        {
            GameRun = Create(game),
            Recordings = RecordingList.Create()
        };
        SetText(ref workspace.GameRun.Games, game.Project);
        var isRecordedAtFirst = workspace.Recordings.IsPlayRecorded;
        workspace.Recordings.IsPlayRecorded = isPlayRecorded;

        workspace.Play();

        Assert.False(isRecordedAtFirst);
        Assert.True(workspace.GameRun.IsRunning);
        Assert.Equal((GameRunKind)kind, workspace.GameRun.Kind);
        UpdateUntilItEnds(ref workspace.GameRun);
        workspace.Recordings.Destroy();
        workspace.GameRun.Destroy();
    }

    [Fact]
    public unsafe void GivenAReplay_WhenAGameIsStarted_ThenItIsNot()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        _ = App.IsReplaying;
        ref var state = ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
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

    [Fact]
    public void GivenAGameThatAnswers_WhenItIsAskedToPauseAndResume_ThenItsStateIsKnown()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            AnswerRequests);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        Assert.False(run.CanPause);
        UpdateUntilState(ref run, GameClockState.Playing);
        Assert.True(run.CanPause);

        GameRunFunctions.Ask(run, GameConnectionFunctions.PauseRequest);
        UpdateUntilState(ref run, GameClockState.Paused);
        GameRunFunctions.Ask(run, GameConnectionFunctions.ResumeRequest);
        UpdateUntilState(ref run, GameClockState.Playing);
        GameRunFunctions.Ask(run, GameConnectionFunctions.StepRequest);
        UpdateUntilState(ref run, GameClockState.Paused);

        Assert.Equal(7, run.Connection.StepCount);
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatAnswers_WhenItIsStopped_ThenItCanNotPauseAndIsForgottenAtItsEnd()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            AnswerRequests);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilState(ref run, GameClockState.Playing);

        GameRunFunctions.Stop(ref run);
        var canPause = run.CanPause;
        UpdateUntilItEnds(ref run);

        Assert.False(canPause);
        Assert.False(run.CanPause);
        Assert.False(run.Connection.IsAlive);
        run.Destroy();
    }

    [Fact]
    public void GivenAPausedGame_WhenItIsStopped_ThenItIsNotPaused()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            AnswerRequests);
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilState(ref run, GameClockState.Playing);
        var isPausedWhilePlaying = run.IsPaused;
        GameRunFunctions.Ask(run, GameConnectionFunctions.PauseRequest);
        UpdateUntilState(ref run, GameClockState.Paused);
        var isPaused = run.IsPaused;

        GameRunFunctions.Stop(ref run);

        var isPausedWhileStopping = run.IsPaused;
        UpdateUntilItEnds(ref run);
        run.Destroy();
        Assert.Equal((false, true, false), (isPausedWhilePlaying, isPaused, isPausedWhileStopping));
    }

    [Fact]
    public void GivenAGameThatIsRecorded_WhenItIsAskedToPause_ThenItGetsNoRequest()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            "while read line; do\necho $line >> requests\nprintf '\\nclock recording 7 116\\n'\ndone\n");
        var run = Create(game);
        GameRunFunctions.Record(ref run, game.Project);
        UpdateUntilState(ref run, GameClockState.Recording);

        GameRunFunctions.Ask(run, GameConnectionFunctions.PauseRequest);
        GameRunFunctions.Stop(ref run);
        UpdateUntilItEnds(ref run);

        Assert.DoesNotContain("pause", System.IO.File.ReadAllLines(Path.Combine(game.FolderPath, "requests")));
        run.Destroy();
    }

    [Fact]
    public void WhenAGameIsStarted_ThenDiagnosticsHasTheMessagesOfEachStepInOrder()
    {
        using var game = new FakeGame(
            "echo '/tools/Assetyard/Cooker.cs(7,3): warning CS0219: Never used [/tools/Assetyard/Assetyard.csproj]'",
            "echo 'assetyard: Cooked 9 assets.'",
            "echo \"$PWD/Storm.cs(41,9): warning CS0168: Never read [$PWD/Games.Fake.csproj]\" >&2",
            "echo '09:05:07.042 fail (Storm.cs:12): Low memory' >&2\necho 'on the output'\nprintf 'crit: No storm\\nat +0x12 +0x34\\n' >&2");
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        string[] expected =
        [
            "Warning Cooker.cs:7 CS0219: Never used",
            "Info  assetyard: Cooked 9 assets.",
            "Warning Storm.cs:41 CS0168: Never read",
            "Error Storm.cs:12 Low memory",
            "Error  No storm\nat +0x12 +0x34",
            "Info  on the output"
        ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), DiagnosticsText.Read(run.Diagnostics).Order(StringComparer.Ordinal));
        Assert.Equal(expected[..4], DiagnosticsText.Read(run.Diagnostics)[..4]);
        Assert.Equal((2, 2, 2), (run.Diagnostics.ErrorCount, run.Diagnostics.WarningCount, run.Diagnostics.InfoCount));
        run.Destroy();
    }

    [Fact]
    public void GivenAGameThatFailed_WhenItIsStartedAgain_ThenDiagnosticsHasOnlyTheNewMessages()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            "if [ -e again ]; then echo second; else : > again; echo first; printf unfinished; fi >&2");
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);
        var first = DiagnosticsText.Read(run.Diagnostics);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["Info  first", "Info  unfinished"], first);
        Assert.Equal(["Info  second"], DiagnosticsText.Read(run.Diagnostics));
        run.Destroy();
    }

    [Fact]
    public void GivenAGameWithManyMessages_WhenItEnds_ThenTheNewestAreInDiagnostics()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            "i=0\nwhile [ $i -lt 5000 ]; do i=$((i+1)); echo \"Message $i of a game that says a lot\"; done >&2");
        var run = Create(game);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        var messages = DiagnosticsText.Read(run.Diagnostics);
        Assert.Equal(5000, run.Diagnostics.InfoCount);
        Assert.InRange(messages.Length, Diagnostics.MaximumEntryCount / 2, Diagnostics.MaximumEntryCount);
        Assert.Equal("Info  Message 5000 of a game that says a lot", messages[^1]);
        Assert.Equal($"Info  Message {5001 - messages.Length} of a game that says a lot", messages[0]);
        run.Destroy();
    }

    [Fact]
    public void GivenTheFileIsTaken_WhenAGameIsStarted_ThenItsMessagesAreInAnother()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            "echo hello >&2");
        var run = Create(game);
        Assert.False(File.CreateFolder(FileFolder.PlayerData, "run-1.txt"u8).IsError);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.Equal(["Info  hello"], DiagnosticsText.Read(run.Diagnostics));
        run.Destroy();
    }

    [Fact]
    public void GivenAProgramThatOutlivesItsGame_WhenTheGameIsStartedAgain_ThenDiagnosticsHasNothingFromIt()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            "if [ -e again ]; then : > go; while [ ! -e gone ]; do sleep 0.01; done; echo second >&2\nelse : > again; (while [ ! -e go ]; do sleep 0.01; done; echo late >&2; : > gone) <&- >&- & fi");
        var run = Create(game);
        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.True(game.HasFile("gone"));
        Assert.Equal(["Info  second"], DiagnosticsText.Read(run.Diagnostics));
        run.Destroy();
    }

    [Fact]
    public void GivenNoPlaceForTheFile_WhenAGameIsStarted_ThenItPlaysAndDiagnosticsSaysWhereTheMessagesAre()
    {
        using var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        var run = Create(game);
        for (var i = 1; i < 10; i++)
        {
            Assert.False(File.CreateFolder(FileFolder.PlayerData, Encoding.UTF8.GetBytes($"run-{i}.txt")).IsError);
        }

        GameRunFunctions.Start(
            ref run,
            game.Project,
            true);
        UpdateUntilItEnds(ref run);

        Assert.True(game.HasStarted("play"));
        Assert.StartsWith("Warning DNA Studio The file for the game's messages couldn't be made", Assert.Single(DiagnosticsText.Read(run.Diagnostics)), StringComparison.Ordinal);
        run.Destroy();
    }

    private static GameRun Create(FakeGame game)
    {
        var run = GameRun.Create();
        SetCommands(ref run, game);
        return run;
    }

    private static void SetCommands(ref GameRun run, FakeGame game)
    {
        SetText(ref run.BuildAssetyardCommand, game.BuildAssetyardCommand);
        SetText(ref run.CookCommand, game.CookCommand);
        SetText(ref run.BuildCommand, game.BuildCommand);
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

    private static void UpdateUntilFile(
        ref GameRun run,
        FakeGame game,
        string name)
    {
        var start = Stopwatch.GetTimestamp();
        while (!game.HasFile(name))
        {
            Update(ref run, start);
        }
    }

    private static void UpdateUntilState(ref GameRun run, GameClockState state)
    {
        var start = Stopwatch.GetTimestamp();
        while (run.Connection.State != state)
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
