// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorHotReloadTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;
    private const int FramesAfterTheBuild = 50;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);
    private static readonly Vector2 PlaybackMenu = new(201, 14);
    private static readonly Vector2 HotReloadItem = new(237, 381);
    private const float CopyBelowRow = 48;

    private static readonly Vector2 FilterField = new(300, 719);
    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly string BuildAssetyardPath = Path.Combine(AppContext.BaseDirectory, "BuildAssetyard.txt");
    private static readonly string WatchAssetsPath = Path.Combine(AppContext.BaseDirectory, "WatchAssets.txt");

    private static readonly string CookedAssetsPath = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");
    private static readonly string BuildWatchCodePath = Path.Combine(AppContext.BaseDirectory, "BuildWatchCode.txt");
    private static readonly string WatchCodePath = Path.Combine(AppContext.BaseDirectory, "WatchCode.txt");
    private static readonly string CodeStatePath = Path.Combine(AppContext.BaseDirectory, "CodeState.txt");

    private readonly string _buildAssetyard = File.ReadAllText(BuildAssetyardPath);
    private readonly string _cookedAssets = File.ReadAllText(CookedAssetsPath);
    private readonly string _watchAssets = File.ReadAllText(WatchAssetsPath);
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("editor-hot-reload-tests-");

    private GameClock _clock = new(60);
    private Plugin _editor;
    private string _window = "Assets";

    private string EventsPath => Path.Combine(_folder.FullName, "events");

    public void Dispose()
    {
        Log.Clear();
        Display.Copied = default;
        SetGameState(false, false);
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        File.WriteAllText(BuildAssetyardPath, _buildAssetyard);
        File.WriteAllText(CookedAssetsPath, _cookedAssets);
        File.WriteAllText(WatchAssetsPath, _watchAssets);
        File.Delete(BuildWatchCodePath);
        File.Delete(WatchCodePath);
        File.Delete(CodeStatePath);
        File.Delete(LayoutPath);
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAGameIsBuilt_ThenTheCommandThatWatchesItsAssetsIsWritten()
    {
        var arguments = GetLines(_watchAssets);

        Assert.Equal("Assetyard.dll", Path.GetFileName(arguments[1]));
        Assert.Equal("watch", arguments[2]);
        Assert.True(Directory.Exists(Path.Combine(arguments[3], "assets", "raw")));
        Assert.Equal(["--gpu-api", GpuDevice.Api.ToString(), "--until-input-ends"], arguments[4..7]);
    }

    [Fact]
    public void WhenAGameIsBuilt_ThenTheCommandThatBuildsAssetyardIsWritten()
    {
        var arguments = GetLines(_buildAssetyard);

        Assert.Equal("build", arguments[1]);
        Assert.True(File.Exists(arguments[2]));
        Assert.Equal(["--configuration", "Release"], arguments[3..5]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void GivenNoWindowOrARecordingOrReplay_WhenHotReloadIsClicked_ThenNothingIsStarted(bool hasWindow, bool isRecordingOrReplaying)
    {
        SetWatchCode("dna-no-such-program", "dna-no-such-program");
        StartOrSkip("dna-no-such-program", hasWindow, isRecordingOrReplaying);

        Show(2);
        ClickHotReload();

        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenAProgramThatIsNotThere_WhenHotReloadStarts_ThenOneErrorIsLogged()
    {
        StartOrSkip(
            "dna-no-such-program",
            true,
            false,
            "dna-no-such-program");

        Show(3);

        Assert.Equal(1, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenHotReload_WhenItsProgramEndsByItself_ThenItTurnsOffWithOneWarning()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartOrSkip($"sh\n-c\necho start >> '{EventsPath}'; exit 3", true, false);

        ShowUntil(() => Log.GetCount(LogLevel.Warning) == 1);
        Show(3);

        Assert.Equal(["start"], File.ReadAllLines(EventsPath));
        Assert.Equal(1, Log.GetCount(LogLevel.Warning));

        ClickHotReload();
        ShowUntil(() => CountEvents() == 2);
    }

    [Fact]
    public void GivenARunningProgram_WhenHotReloadIsClickedAgainAndAgain_ThenItStopsAndStartsEachTime()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartOrSkip($"sh\n-c\necho start >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", true, false);
        string[] events = ["start", "end", "start", "end"];

        for (var i = 0; i < events.Length; i++)
        {
            ShowUntil(() => CountEvents() == i + 1);
            ClickHotReload();
        }

        Assert.Equal(events, File.ReadAllLines(EventsPath)[..events.Length]);
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenAProgramWithABuild_WhenHotReloadStarts_ThenTheProgramStartsOnceItsBuildEnds()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartOrSkip(
            $"sh\n-c\necho start >> '{EventsPath}'; cat",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'; sleep 0.05; echo built >> '{EventsPath}'");

        ShowUntil(() => CountEvents() == 3);

        Assert.Equal(["build", "built", "start"], File.ReadAllLines(EventsPath));
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenHotReload_WhenItsBuildFails_ThenItTurnsOffWithOneWarning()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartOrSkip(
            $"sh\n-c\necho start >> '{EventsPath}'",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'; exit 1");

        ShowUntil(() => Log.GetCount(LogLevel.Warning) == 1);
        Show(3);

        Assert.Equal(["build"], File.ReadAllLines(EventsPath));
        Assert.Equal(1, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenABuildThatRuns_WhenHotReloadIsTurnedOff_ThenTheProgramDoesNotStart()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartOrSkip(
            $"sh\n-c\necho start >> '{EventsPath}'",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'; cat; echo built >> '{EventsPath}'");

        ShowUntil(() => CountEvents() == 1);
        ClickHotReload();
        ShowUntil(() => CountEvents() == 2);
        var framesLeft = FramesAfterTheBuild;
        ShowUntil(() => framesLeft-- == 0);

        Assert.Equal(["build", "built"], File.ReadAllLines(EventsPath));
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenABuildThatRuns_WhenHotReloadIsTurnedOffAndOn_ThenTheProgramStartsOnce()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var finishBuildPath = Path.Combine(_folder.FullName, "finish-build");
        StartOrSkip(
            $"sh\n-c\necho start >> '{EventsPath}'; cat",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'; until [ -e '{finishBuildPath}' ]; do sleep 0.01; done; echo built >> '{EventsPath}'");

        ShowUntil(() => CountEvents() == 1);
        ClickHotReload();
        ClickHotReload();
        File.WriteAllText(finishBuildPath, string.Empty);
        ShowUntil(() => CountEvents() == 3);

        Assert.Equal(["build", "built", "start"], File.ReadAllLines(EventsPath));
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenTwoToolsWithBuilds_WhenHotReloadStarts_ThenTheyAreBuiltInTurnAndBothRun()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode(
            $"sh\n-c\necho code >> '{EventsPath}'; cat",
            $"sh\n-c\necho build >> '{EventsPath}'; sleep 0.05; echo built >> '{EventsPath}'");
        StartOrSkip(
            $"sh\n-c\necho assets >> '{EventsPath}'; cat",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'; sleep 0.05; echo built >> '{EventsPath}'");

        ShowUntil(() => CountEvents() == 6);

        var events = File.ReadAllLines(EventsPath);
        Assert.Equal(["build", "built", "build", "built"], events.Where(static x => x.StartsWith("buil", StringComparison.Ordinal)));
        Assert.Contains("assets", events);
        Assert.Contains("code", events);
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
    }

    [Fact]
    public void GivenTwoTools_WhenOneFails_ThenTheOtherRunsOnAndTheButtonStartsBothAgain()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", "true");
        StartOrSkip($"sh\n-c\necho assets >> '{EventsPath}'; exit 3", true, false);

        ShowUntil(() => CountEvents() == 2 && Log.GetCount(LogLevel.Warning) == 1);
        Show(3);
        Assert.Equal(["assets", "code"], File.ReadAllLines(EventsPath).Order());

        ClickHotReload();
        ShowUntil(() => CountEvents() == 3);
        ClickHotReload();
        ShowUntil(() => CountEvents() == 5 && Log.GetCount(LogLevel.Warning) == 2);

        Assert.Equal(["assets", "assets", "code", "code", "end"], File.ReadAllLines(EventsPath).Order());
    }

    [Fact]
    public void GivenAGameWithoutRawAssets_WhenHotReloadStarts_ThenItsCodeIsWatched()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", "true");
        StartOrSkip(null, true, false);

        ShowUntil(() => CountEvents() == 1);
        ClickHotReload();
        ShowUntil(() => CountEvents() == 2);

        Assert.Equal(["code", "end"], File.ReadAllLines(EventsPath));
        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenOnlyWatchCode_WhenItFails_ThenHotReloadIsOffUntilItIsClicked()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; exit 3", "true");
        StartOrSkip(null, true, false);

        ShowUntil(() => Log.GetCount(LogLevel.Warning) == 1);
        ClickHotReload();
        ShowUntil(() => CountEvents() == 2);

        Assert.Equal(["code", "code"], File.ReadAllLines(EventsPath));
    }

    [Fact]
    public void GivenTwoTools_WhenOneCannotBeStarted_ThenTheOtherRunsAndThereIsOneError()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat", "true");
        StartOrSkip(
            "cat",
            true,
            false,
            "dna-no-such-program");

        ShowUntil(() => CountEvents() == 1);

        Assert.Equal(1, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenACommandThatCannotBeRead_WhenHotReloadStarts_ThenItsErrorsAreNotRepeated()
    {
        StartOrSkip("cat", true, false);
        File.Delete(BuildAssetyardPath);

        Show(1);
        var errorCount = Log.GetCount(LogLevel.Error);
        Show(3);

        Assert.True(errorCount > 0);
        Assert.Equal(errorCount, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenABuildOfWatchCodeThatRuns_WhenHotReloadIsTurnedOffAndOn_ThenAssetyardWaitsForIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", $"sh\n-c\necho code >> '{EventsPath}'; while [ -d '{_folder.FullName}' ]; do sleep 0.01; done");
        StartOrSkip(
            $"sh\n-c\necho assets >> '{EventsPath}'; cat; echo end >> '{EventsPath}'",
            true,
            false,
            $"sh\n-c\necho build >> '{EventsPath}'");

        ShowUntil(() => CountEvents() == 3);
        ClickHotReload();
        ShowUntil(() => CountEvents() == 4);
        ClickHotReload();
        var framesLeft = FramesAfterTheBuild;
        ShowUntil(() => framesLeft-- == 0);

        Assert.Equal(4, CountEvents());
    }

    [Fact]
    public void GivenTwoRunningTools_WhenTheEditorIsDestroyed_ThenBothStop()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", "true");
        StartOrSkip($"sh\n-c\necho assets >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", true, false);
        ShowUntil(() => CountEvents() == 2);

        _editor.Destroy();

        Assert.True(System.Threading.SpinWait.SpinUntil(() => CountEvents() == 4, MostTime));
    }

    [Theory]
    [InlineData("Building", UiIcon.Refresh)]
    [InlineData("Failed", UiIcon.Error)]
    [InlineData("Unchanged", UiIcon.Warning)]
    public void GivenCodeThatIsReady_WhenItsStateChanges_ThenTheStateIsShownInTheStatusBar(string state, UiIcon icon)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "true");
        File.WriteAllText(CodeStatePath, "Ready");
        StartOrSkip(null, true, false);
        Show(3);
        Assert.NotNull(FindInStatusBar(UiIcon.Bolt));

        File.WriteAllText(CodeStatePath, state);
        ShowUntil(() => FindInStatusBar(icon) != null);

        Assert.Null(FindInStatusBar(UiIcon.Bolt));

        File.WriteAllText(CodeStatePath, "Ready");
        ShowUntil(() => FindInStatusBar(icon) == null);
    }

    [Fact]
    public void GivenCodeThatFailed_WhenHotReloadIsTurnedOff_ThenItsStateIsNotShown()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "true");
        File.WriteAllText(CodeStatePath, "Failed");
        StartOrSkip(null, true, false);
        ShowUntil(() => FindInStatusBar(UiIcon.Error) != null);

        ClickHotReload();
        Show(1);

        Assert.Null(FindInStatusBar(UiIcon.Error));
    }

    [Fact]
    public void GivenAnOldState_WhenWatchCodeIsBuilt_ThenTheStateIsNotShown()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "cat");
        File.WriteAllText(CodeStatePath, "Failed");
        StartOrSkip(null, true, false);

        Show(FramesAfterTheBuild);

        Assert.Null(FindInStatusBar(UiIcon.Error));
    }

    [Fact]
    public void GivenARunningTool_WhenHotReloadIsClickedInThePlaybackMenu_ThenTheToolStops()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", "true");
        StartOrSkip(null, true, false);
        ShowUntil(() => CountEvents() == 1);

        Click(PlaybackMenu);
        Show(3);
        Assert.Contains(Ui.State.Quads.AsSpan().ToArray(), static x => x.Kind == UiQuadKind.Icon && x.Index == (uint)UiIcon.Check && x.TopLeft.Y < HotReloadItem.Y && x.BottomRight.Y > HotReloadItem.Y);
        Click(HotReloadItem);

        ShowUntil(() => CountEvents() == 2);
    }

    [Fact]
    public void GivenARunningTool_WhenHotReloadIsUncheckedInTheStatusBar_ThenTheToolStops()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode($"sh\n-c\necho code >> '{EventsPath}'; cat; echo end >> '{EventsPath}'", "true");
        StartOrSkip(null, true, false);
        ShowUntil(() => CountEvents() == 1);

        Click(FindInStatusBar(UiIcon.Bolt)!.Value);
        Show(3);
        Click(FindIcons(UiIcon.Check)[^1]);

        ShowUntil(() => CountEvents() == 2);
    }

    [Fact]
    public void GivenHotReload_WhenAnAssetIsReloaded_ThenTheStatusBarSaysSoForFiveSeconds()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "true");
        StartOrSkip(null, true, false);
        Show(3);
        Assert.Null(FindInStatusBar(UiIcon.Success));

        Assets.NoteReload("Storm.texture"u8);
        Show(300);
        Assert.NotNull(FindInStatusBar(UiIcon.Success));

        Show(20);
        Assert.Null(FindInStatusBar(UiIcon.Success));
        Assert.NotNull(FindInStatusBar(UiIcon.Bolt));
    }

    [Fact]
    public void GivenErrorsOfTheCode_WhenItIsBuiltAgain_ThenTheyAreInDiagnosticsUntilABuildWorks()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Failed\n09:08:07.000\tA.cs:1\tCS0103: oops\n09:08:07.000\tB.cs:2\tCS1002: ; expected");
        ShowUntil(() => FindErrorRows().Length == 2);

        File.WriteAllText(CodeStatePath, "Building");
        ShowUntil(() => FindInStatusBar(UiIcon.Refresh) != null);
        Assert.Equal(2, FindErrorRows().Length);

        File.WriteAllText(CodeStatePath, "Failed\n09:08:07.000\tB.cs:2\tCS1002: ; expected");
        ShowUntil(() => FindErrorRows().Length == 1);

        File.WriteAllText(CodeStatePath, "Ready");
        ShowUntil(() => FindErrorRows().Length == 0);
        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenErrorsOfTheCode_WhenOneIsClicked_ThenItIsOpenUntilTheNextClickOrTheErrorsChange()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Failed\n09:08:07.000\tA.cs:1\tCS0103: oops\n09:08:07.000\tB.cs:2\tCS1002: ; expected");
        ShowUntil(() => FindErrorRows().Length == 2);
        Show(2);
        var closed = FindErrorRows();

        Click(closed[0]);
        Show(2);
        var opened = FindErrorRows();
        Assert.Equal(closed[0], opened[0]);
        Assert.True(opened[1].Y > closed[1].Y);

        Show(FramesAfterTheBuild);
        Assert.Equal(opened, FindErrorRows());

        Click(opened[0]);
        Show(2);
        Assert.Equal(closed, FindErrorRows());
        Click(closed[0]);
        Show(2);
        Assert.Equal(opened, FindErrorRows());

        File.WriteAllText(CodeStatePath, "Failed\n09:08:07.000\tC.cs:3\tCS0103: oh\n09:08:07.000\tB.cs:2\tCS1002: ; expected");
        ShowUntil(() => FindErrorRows().SequenceEqual(closed));
    }

    [Fact]
    public void GivenAnErrorOfTheCode_WhenTheErrorsButtonIsClicked_ThenTheErrorIsHidden()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Failed\n09:08:07.000\tA.cs:1\tCS0103: oops");
        ShowUntil(() => FindErrorRows().Length == 1);
        Show(2);

        Click(FindErrorIcons()[0]);
        Show(2);

        Assert.Empty(FindErrorRows());
    }

    [Fact]
    public void GivenCodeThatIsReady_WhenItsBuildFails_ThenTheErrorIsCountedOnTheTabAndTheButton()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Ready");
        Show(3);
        Assert.Equal(0, CountErrorBadges());

        File.WriteAllText(CodeStatePath, "Failed\n09:08:07.000\tA.cs:1\tCS0103: oops");

        ShowUntil(() => CountErrorBadges() == 2);
        File.WriteAllText(CodeStatePath, "Ready");
        ShowUntil(() => CountErrorBadges() == 0);
    }

    [Fact]
    public void GivenAnErrorOfTheCode_WhenHotReloadIsTurnedOff_ThenTheErrorIsGone()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Failed\n09:08:07.000\tA.cs:1\tCS0103: oops");
        ShowUntil(() => FindErrorRows().Length == 1);

        ClickHotReload();
        Show(1);

        Assert.Empty(FindErrorRows());
    }

    [Fact]
    public void GivenAWarningInTheLog_WhenTheCodesBuildFails_ThenItsErrorIsAboveTheLog()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Ready");
        Log.Warning("The storm has no eye"u8);
        Show(3);
        var warning = FindRowIcon(UiIcon.Warning);

        File.WriteAllText(CodeStatePath, "Failed\n09:08:07.000\tA.cs:1\tCS0103: oops");
        ShowUntil(() => FindErrorRows().Length == 1);
        Show(2);

        Assert.Equal(warning, FindErrorRows()[0]);
        Assert.True(FindRowIcon(UiIcon.Warning).Y > warning.Y);
    }

    [Theory]
    [InlineData("A.cs:1", "09:08:07.000 Error: CS0103: oops (A.cs:1)")]
    [InlineData("", "09:08:07.000 Error: CS0103: oops")]
    public void GivenAnErrorOfTheCodeThatIsOpen_WhenCopyIsClicked_ThenTheWholeErrorIsCopied(string source, string copied)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics($"Failed\n09:08:07.000\t{source}\tCS0103: oops");
        ShowUntil(() => FindErrorRows().Length == 1);
        Show(2);
        var row = FindErrorRows()[0];

        Click(row);
        Show(2);
        Click(new Vector2(60, row.Y + CopyBelowRow));

        Assert.Equal(copied, ReadCopied());
    }

    [Theory]
    [InlineData("b.CS")]
    [InlineData("EXPECTED")]
    public void GivenErrorsOfTheCode_WhenAFilterIsTyped_ThenItFindsThemByMessageOrSource(string search)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        StartWithDiagnostics("Failed\n09:08:07.000\tA.cs:1\tCS0103: oops\n09:08:07.000\tB.cs:2\tCS1002: ; expected");
        ShowUntil(() => FindErrorRows().Length == 2);
        Show(2);

        Click(FilterField);
        Type(search);

        Assert.Single(FindErrorRows());

        Type("x");
        Assert.Empty(FindErrorRows());
    }

    private static string ReadCopied()
    {
        ref var copied = ref Display.Copied;
        return Encoding.UTF8.GetString(((ReadOnlySpan<byte>)copied.Text)[..copied.TextLength]);
    }

    private static int CountErrorBadges()
    {
        var color = Ui.Settings.Colors.Error;
        return Ui.State.Quads.AsSpan().ToArray().Count(x => x.Kind == UiQuadKind.Rectangle && x.Color == color);
    }

    private void Type(string text)
    {
        foreach (var character in text)
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.Text,
                Character = character
            };
            _ = Ui.HandleEvent(inputEvent);
        }

        Show(2);
    }

    private void StartWithDiagnostics(string codeState)
    {
        _window = "Diagnostics";
        SetWatchCode("cat", "true");
        File.WriteAllText(CodeStatePath, codeState);
        StartOrSkip(null, true, false);
    }

    private static Vector2[] FindErrorRows()
    {
        return [.. FindErrorIcons().Skip(1)];
    }

    private static Vector2 FindRowIcon(UiIcon icon)
    {
        return FindIcons(icon)[1];
    }

    private static Vector2[] FindErrorIcons()
    {
        return FindIcons(UiIcon.Error);
    }

    private static Vector2[] FindIcons(UiIcon icon)
    {
        var toolbarBottom = EditorUi.MenuBarHeight + EditorUi.ToolbarHeight;
        return Ui.State.Quads.AsSpan().ToArray()
            .Where(x => x.Kind == UiQuadKind.Icon && x.Index == (uint)icon && x.TopLeft.Y > toolbarBottom && x.BottomRight.Y < Height - EditorUi.StatusBarHeight)
            .Select(static x => (x.TopLeft + x.BottomRight) / 2)
            .OrderBy(static x => x.Y)
            .ToArray();
    }

    private static Vector2? FindInStatusBar(UiIcon icon)
    {
        var top = Height - EditorUi.StatusBarHeight;
        for (var i = 0; i < Ui.State.Quads.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Quads[i];
            if (quad.Kind == UiQuadKind.Icon && quad.Index == (uint)icon && quad.TopLeft.Y >= top)
            {
                return (quad.TopLeft + quad.BottomRight) / 2;
            }
        }

        return null;
    }

    private static void SetWatchCode(string arguments, string buildArguments)
    {
        File.WriteAllText(WatchCodePath, arguments);
        File.WriteAllText(BuildWatchCodePath, buildArguments);
    }

    private static string[] GetLines(string text)
    {
        return text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private static void SetGameState(bool hasWindow, bool isRecordingOrReplaying)
    {
        unsafe
        {
            var state = Memory.GetSharedState<GameSharedState>("Game"u8, out _);
            state->HasWindow = hasWindow;
            state->IsRecordingOrReplaying = isRecordingOrReplaying;
        }
    }

    private int CountEvents()
    {
        return File.Exists(EventsPath) ? File.ReadAllLines(EventsPath).Length : 0;
    }

    private void ShowUntil(Func<bool> isDone)
    {
        var start = Stopwatch.GetTimestamp();
        while (!isDone())
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            Show(1);
            System.Threading.Thread.Sleep(1);
        }
    }

    private void Show(int frameCount)
    {
        for (var i = 0; i < frameCount; i++)
        {
            Ui.BeginFrame(
                Width,
                Height,
                1,
                TimeSpan.FromMilliseconds(16));
            _ = _editor.Show(ref _clock);
        }
    }

    private void ClickHotReload()
    {
        Show(2);
        Click(PlaybackMenu);
        Show(3);
        Click(HotReloadItem);
    }

    private void Click(Vector2 position)
    {
        Handle(InputEventType.MouseMove, position);
        Show(2);
        Handle(InputEventType.MouseButtonDown, position);
        Show(1);
        Handle(InputEventType.MouseButtonUp, position);
        Show(1);
    }

    private static void Handle(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void StartOrSkip(
        string? arguments,
        bool hasWindow,
        bool isRecordingOrReplaying,
        string? buildArguments = null)
    {
        File.WriteAllText(LayoutPath, $"window bottom open 0 0 {_window}\n");
        File.WriteAllText(BuildAssetyardPath, buildArguments ?? "true");
        if (arguments == null)
        {
            File.Delete(WatchAssetsPath);
        }
        else
        {
            File.WriteAllText(WatchAssetsPath, arguments);
        }

        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        SetGameState(hasWindow, isRecordingOrReplaying);
        if (arguments == null)
        {
            File.Delete(CookedAssetsPath);
        }

        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        Log.Clear();
        var show = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        Assert.True(_editor.HandleEvent(show));
    }
}
