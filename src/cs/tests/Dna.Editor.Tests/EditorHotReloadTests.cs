// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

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

    private string EventsPath => Path.Combine(_folder.FullName, "events");

    public void Dispose()
    {
        Log.Clear();
        SetGameState(false, false);
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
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
    public void TheBuildWritesTheCommandThatWatchesTheGamesAssets()
    {
        var arguments = GetLines(_watchAssets);

        Assert.Equal("Assetyard.dll", Path.GetFileName(arguments[1]));
        Assert.Equal("watch", arguments[2]);
        Assert.True(Directory.Exists(Path.Combine(arguments[3], "Assets", "Raw")));
        Assert.Equal(["--gpu-api", GpuDevice.Api.ToString(), "--until-input-ends"], arguments[4..7]);
    }

    [Fact]
    public void TheBuildWritesTheCommandThatBuildsAssetyard()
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
    public void NothingIsStartedWithoutAWindowOrInARecordingOrReplay(bool hasWindow, bool isRecordingOrReplaying)
    {
        SetWatchCode("dna-no-such-program", "dna-no-such-program");
        StartOrSkip("dna-no-such-program", hasWindow, isRecordingOrReplaying);

        Show(2);
        ClickHotReload();

        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void AProgramThatIsntThereTurnsHotReloadOffWithOneError()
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
    public void AProgramThatEndsByItselfTurnsHotReloadOffWithOneWarning()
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
    public void TheButtonStopsAndStartsTheProgramEachTime()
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
    public void TheProgramStartsOnceItsBuildEnds()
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
    public void ABuildThatFailsTurnsHotReloadOffWithOneWarning()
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
    public void TurningHotReloadOffDuringTheBuildDoesntStartTheProgram()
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
    public void TurningHotReloadOffAndOnDuringTheBuildStartsTheProgramOnce()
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
    public void ToolsAreBuiltOneAfterTheOtherAndThenBothRun()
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
    public void AToolThatFailsLeavesTheOtherRunningAndStartsAgainWithTheButton()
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
    public void AGameWithoutRawAssetsStillWatchesItsCode()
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
    public void WatchCodeThatFailsAloneTurnsHotReloadOff()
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
    public void AToolThatCantBeStartedLeavesTheOtherRunning()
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
    public void ACommandThatCantBeReadTurnsHotReloadOff()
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
    public void AssetyardWaitsForWatchCodesBuildWhenTurnedOffAndOn()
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
    public void DestroyingTheEditorStopsBothTools()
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
    public void TheCodesStateIsShownWithoutMovingTheButtons(string state, UiIcon icon)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "true");
        File.WriteAllText(CodeStatePath, "Ready");
        StartOrSkip(null, true, false);
        Show(3);
        var button = FindInToolbar(UiIcon.Bolt);

        Assert.Null(FindInToolbar(icon));
        File.WriteAllText(CodeStatePath, state);
        ShowUntil(() => FindInToolbar(icon) != null);
        Assert.Equal(button, FindInToolbar(UiIcon.Bolt));
        Assert.All(Ui.State.Quads.AsSpan().ToArray(), static x => Assert.True(x.ShapeBottomRight.X <= Width));

        File.WriteAllText(CodeStatePath, "Ready");
        ShowUntil(() => FindInToolbar(icon) == null);
    }

    [Fact]
    public void TheCodesStateIsntShownWhileHotReloadIsOff()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "true");
        File.WriteAllText(CodeStatePath, "Failed");
        StartOrSkip(null, true, false);
        ShowUntil(() => FindInToolbar(UiIcon.Error) != null);

        ClickHotReload();
        Show(1);

        Assert.Null(FindInToolbar(UiIcon.Error));
    }

    [Fact]
    public void AnOldStateIsntShownWhileWatchCodeIsBuilt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        SetWatchCode("cat", "cat");
        File.WriteAllText(CodeStatePath, "Failed");
        StartOrSkip(null, true, false);

        Show(FramesAfterTheBuild);

        Assert.Null(FindInToolbar(UiIcon.Error));
    }

    [Fact]
    public void ThePlaybackMenuTurnsHotReloadOff()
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

    private static Vector2? FindInToolbar(UiIcon icon)
    {
        var bottom = Ui.MenuBarHeight + Ui.ToolbarHeight;
        for (var i = 0; i < Ui.State.Quads.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Quads[i];
            if (quad.Kind == UiQuadKind.Icon && quad.Index == (uint)icon && quad.BottomRight.Y <= bottom)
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
        Click(FindInToolbar(UiIcon.Bolt)!.Value);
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
        File.WriteAllText(LayoutPath, "window bottom open 0 0 Assets\n");
        File.WriteAllText(BuildAssetyardPath, buildArguments ?? "true");
        if (arguments == null)
        {
            File.Delete(WatchAssetsPath);
        }
        else
        {
            File.WriteAllText(WatchAssetsPath, arguments);
        }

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
