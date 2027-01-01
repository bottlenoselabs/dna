// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class RecordingListFunctionsTests : IDisposable
{
    private const string Text = "1 Time 0.0166667\n1 KeyDown W\n2 Time 0.0166667\n";

    private readonly DirectoryInfo _game = Directory.CreateTempSubdirectory("recorded game-");
    private readonly StringBounded _result;
    private RecordingList _list;
    private GameRun _run;

    public RecordingListFunctionsTests()
    {
        TestMemory.InitializeShared();
        _list = RecordingList.Create();
        _run = GameRun.Create();
        _result = StringBounded.Create(Memory.Allocator, 4096);
    }

    private byte[] Project => Encoding.UTF8.GetBytes(Path.Combine(_game.FullName, "Games.Fake.csproj"));

    private string Chosen => Encoding.UTF8.GetString(_list.Chosen.AsUtf8());

    public void Dispose()
    {
        _result.Destroy();
        _run.Destroy();
        _list.Destroy();
        _game.Delete(true);
    }

    [Fact]
    public void GivenAGameWithoutRecordings_WhenTheListIsUpdated_ThenItIsEmptyWithoutAProblem()
    {
        Update();

        Assert.True(_list.Recordings.IsEmpty);
        Assert.True(_list.Problem.IsEmpty);
        Assert.True(_list.Chosen.IsEmpty);
    }

    [Fact]
    public void GivenRecordingsAndOtherFiles_WhenTheListIsUpdated_ThenItHasTheRecordingsWithTheNewestFirst()
    {
        WriteFile("2026-12-28_10-00-00.recording", "123");
        WriteFile("2026-12-29_09-00-00.txt", "12345");
        WriteFile("2026-12-28_23-59-59.recording", "1");
        WriteFile("notes.md", string.Empty);

        Update();

        Assert.Equal(["2026-12-29_09-00-00.txt", "2026-12-28_23-59-59.recording", "2026-12-28_10-00-00.recording"], GetNames());
        Assert.Equal(5, _list.Recordings[0].Bytes);
        Assert.Equal(1, _list.Recordings[1].Bytes);
        Assert.Equal(3, _list.Recordings[2].Bytes);
        Assert.Equal("2026-12-29_09-00-00.txt", Chosen);
    }

    [Fact]
    public void GivenMoreRecordingsThanFit_WhenTheListIsUpdated_ThenItHasTheNewest()
    {
        var capacity = _list.Recordings.Capacity;
        for (var i = 0; i < capacity * 2; i++)
        {
            WriteFile($"{i:D5}.recording", string.Empty);
        }

        Update();

        var names = GetNames();
        Assert.Equal(capacity, names.Length);
        Assert.Equal($"{(capacity * 2) - 1:D5}.recording", names[0]);
        Assert.Equal($"{capacity:D5}.recording", names[^1]);
    }

    [Fact]
    public void GivenAChosenRecording_WhenTheListIsReadAgainAfterARun_ThenItIsStillChosen()
    {
        WriteFile("a.recording", string.Empty);
        WriteFile("b.recording", string.Empty);
        Update();
        RecordingListFunctions.Choose(_list, "a.recording"u8);

        FinishRun(GameRunKind.Playing);

        Assert.Equal("a.recording", Chosen);
    }

    [Fact]
    public void WhenAGameWasRecorded_ThenItsNewRecordingIsChosen()
    {
        WriteFile("z.recording", string.Empty);
        Update();
        WriteFile("new.recording", string.Empty);

        FinishRun(GameRunKind.Recording);

        Assert.Equal(["z.recording", "new.recording"], GetNames());
        Assert.Equal("new.recording", Chosen);
    }

    [Fact]
    public void GivenAChosenRecording_WhenAGameCouldNotBeRecorded_ThenItIsStillChosen()
    {
        WriteFile("a.recording", string.Empty);
        WriteFile("b.recording", string.Empty);
        Update();
        RecordingListFunctions.Choose(_list, "a.recording"u8);

        FinishRun(GameRunKind.Recording);

        Assert.Equal("a.recording", Chosen);
    }

    [Fact]
    public void GivenNoGames_WhenTheListIsUpdated_ThenItIsEmpty()
    {
        RecordingListFunctions.Update(
            ref _list,
            _run,
            default);

        Assert.True(_list.Recordings.IsEmpty);
        Assert.True(_list.Problem.IsEmpty);
    }

    [Fact]
    public void GivenAReadList_WhenARecordingIsAddedAndASecondHasPassed_ThenItIsListed()
    {
        WriteFile("a.recording", string.Empty);
        Update();
        WriteFile("b.recording", "12");
        Update();
        var namesBefore = GetNames();

        UpdateLater();

        Assert.Equal(["a.recording"], namesBefore);
        Assert.Equal(["b.recording", "a.recording"], GetNames());
        Assert.Equal(2, _list.Recordings[0].Bytes);
        Assert.Equal("a.recording", Chosen);
    }

    [Fact]
    public void GivenAGameWithRecordings_WhenThereAreNoGames_ThenTheListIsEmpty()
    {
        WriteFile("a.recording", string.Empty);
        Update();

        RecordingListFunctions.Update(
            ref _list,
            _run,
            default);

        Assert.True(_list.Recordings.IsEmpty);
        Assert.True(_list.Chosen.IsEmpty);
    }

    [Fact]
    public void GivenANewRecordingWasChosen_WhenAnotherIsChosenAndTheListIsUpdated_ThenItStaysChosen()
    {
        WriteFile("a.recording", string.Empty);
        WriteFile("new.recording", string.Empty);
        Update();
        FinishRun(GameRunKind.Recording);
        RecordingListFunctions.Choose(_list, "a.recording"u8);

        Update();

        Assert.Equal("a.recording", Chosen);
    }

    [Fact]
    public void GivenAnEarlierRecording_WhenTheGameIsPlayedWithoutRecording_ThenTheChosenOneStays()
    {
        WriteFile("a.recording", string.Empty);
        WriteFile("new.recording", string.Empty);
        Update();
        RecordingListFunctions.Choose(_list, "a.recording"u8);

        FinishRun(GameRunKind.Playing);

        Assert.Equal("a.recording", Chosen);
    }

    [Fact]
    public void GivenAGameIsRunning_WhenAnotherIsChosen_ThenItsRecordingsAreListed()
    {
        WriteFile("a.recording", string.Empty);
        Update();
        _run.Step = GameRunStep.Playing;

        UpdateOther();
        _run.Step = GameRunStep.None;

        Assert.True(_list.Recordings.IsEmpty);
    }

    [Fact]
    public void GivenTwoGamesWithTheSameNames_WhenTheGameIsChanged_ThenTheSizesAreItsOwn()
    {
        WriteFile("a.recording", "1");
        _ = _game.CreateSubdirectory("other/recordings");
        System.IO.File.WriteAllText(_game.FullName + "/other/recordings/a.recording", "123");
        Update();

        UpdateOther();

        Assert.Equal(3, _list.Recordings[0].Bytes);
    }

    [Fact]
    public void GivenANameWithALineBreak_WhenTheListIsUpdated_ThenItIsNotListed()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no such names.");
        WriteFile("a\nb.recording", string.Empty);

        Update();

        Assert.True(_list.Recordings.IsEmpty);
    }

    [Fact]
    public void GivenMoreNamesThanFit_WhenTheFilesAreRemoved_ThenTheProblemIsShownUntilThen()
    {
        var length = 200;
        var count = (_list.Names.Capacity / length) + 1;
        for (var i = 0; i < count; i++)
        {
            WriteFile($"{i:D5}".PadRight(length, 'x'), string.Empty);
        }

        Update();
        var problem = Encoding.UTF8.GetString(_list.Problem.AsUtf8());
        Directory.Delete(GetPath(string.Empty), true);
        UpdateLater();

        Assert.Contains("are longer than", problem, StringComparison.Ordinal);
        Assert.True(_list.Problem.IsEmpty);
    }

    [Fact]
    public void GivenAFileThatIsNotARecording_WhenItIsSavedAsText_ThenTheProblemIsShown()
    {
        WriteFile("bug.recording", "This isn't one.");
        Update();

        RecordingListFunctions.SaveAsText(ref _list, _result);

        Assert.False(_result.IsEmpty);
        Assert.False(System.IO.File.Exists(GetPath("bug.txt")));
    }

    [Fact]
    public unsafe void GivenAReplay_WhenARecordingIsSavedAsText_ThenNoFileIsWritten()
    {
        CreateRecording("bug");
        Update();
        _ = App.IsReplaying;
        ref var state = ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
        state.IsReplaying = true;

        RecordingListFunctions.SaveAsText(ref _list, _result);
        state.IsReplaying = false;

        Assert.Equal("A replay doesn't save files.", Encoding.UTF8.GetString(_result.AsUtf8()));
        Assert.False(System.IO.File.Exists(GetPath("bug.txt")));
    }

    [Fact]
    public void WhenTheGameIsChanged_ThenItsOwnRecordingsAreListed()
    {
        WriteFile("a.recording", string.Empty);
        Update();

        UpdateOther();

        Assert.True(_list.Recordings.IsEmpty);
        Assert.True(_list.Chosen.IsEmpty);
    }

    [Fact]
    public void GivenARecording_WhenItIsSavedAsText_ThenTheTextIsBesideIt()
    {
        CreateRecording("bug");
        Update();

        RecordingListFunctions.SaveAsText(ref _list, _result);

        Assert.Equal("Saved in Fake, as recordings/bug.txt.", Encoding.UTF8.GetString(_result.AsUtf8()));
        Assert.Contains("1 KeyDown W\n", System.IO.File.ReadAllText(GetPath("bug.txt")), StringComparison.Ordinal);
        Assert.Equal(["bug.txt", "bug.recording"], GetNames());
        Assert.Equal("bug.recording", Chosen);
    }

    [Fact]
    public void GivenATextWithTheSameName_WhenARecordingIsSavedAsText_ThenTheTextIsKept()
    {
        CreateRecording("bug");
        WriteFile("bug.txt", "mine");
        Update();
        RecordingListFunctions.Choose(_list, "bug.recording"u8);

        RecordingListFunctions.SaveAsText(ref _list, _result);

        Assert.Equal("bug.txt is there already.", Encoding.UTF8.GetString(_result.AsUtf8()));
        Assert.Equal("mine", System.IO.File.ReadAllText(GetPath("bug.txt")));
    }

    [Theory]
    [InlineData("bug.recording", true)]
    [InlineData("bug.txt", false)]
    public void WhenARecordingIsChosen_ThenOnlyABinaryOneCanBeSavedAsText(string name, bool canSave)
    {
        RecordingListFunctions.Choose(_list, Encoding.UTF8.GetBytes(name));

        Assert.Equal(canSave, RecordingListFunctions.CanSaveAsText(_list));
    }

    private void Update()
    {
        RecordingListFunctions.Update(
            ref _list,
            _run,
            Project);
    }

    private void UpdateLater()
    {
        _list.ReadTimestamp -= 2 * System.Diagnostics.Stopwatch.Frequency;
        Update();
    }

    private void UpdateOther()
    {
        RecordingListFunctions.Update(
            ref _list,
            _run,
            Encoding.UTF8.GetBytes(Path.Combine(_game.FullName, "other", "Games.Other.csproj")));
    }

    private void FinishRun(GameRunKind kind)
    {
        _run.Project.Clear();
        _ = _run.Project.Append(Project);
        _run.RecordingPath.Clear();
        _ = _run.RecordingPath.Append("/recordings/new.recording"u8);
        _run.Kind = kind;
        _run.Step = GameRunStep.Playing;
        Update();
        _run.Step = GameRunStep.None;
        Update();
    }

    private string GetPath(string name)
    {
        return _game.FullName + "/recordings/" + name;
    }

    private void WriteFile(string name, string text)
    {
        _ = _game.CreateSubdirectory("recordings");
        System.IO.File.WriteAllText(GetPath(name), text);
    }

    private void CreateRecording(string name)
    {
        WriteFile("made.txt", Text);
        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(GetPath("made.txt")), Encoding.UTF8.GetBytes(GetPath(name + ".recording")));
        System.IO.File.Delete(GetPath("made.txt"));
        Assert.False(converted.IsError);
    }

    private string[] GetNames()
    {
        var names = new List<string>();
        foreach (ref readonly var recording in _list.Recordings)
        {
            names.Add(Encoding.UTF8.GetString(RecordingListFunctions.GetName(_list, recording).AsUtf8()));
        }

        return [.. names];
    }
}
