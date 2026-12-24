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
    private static readonly Vector2 HotReloadButton = new(24, 716);
    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly string BuildAssetyardPath = Path.Combine(AppContext.BaseDirectory, "BuildAssetyard.txt");
    private static readonly string WatchAssetsPath = Path.Combine(AppContext.BaseDirectory, "WatchAssets.txt");

    private readonly string _buildAssetyard = File.ReadAllText(BuildAssetyardPath);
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
        File.WriteAllText(WatchAssetsPath, _watchAssets);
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
        StartOrSkip("dna-no-such-program", hasWindow, isRecordingOrReplaying);

        Show(2);
        Click(HotReloadButton);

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
            Click(HotReloadButton);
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
        Click(HotReloadButton);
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
        Click(HotReloadButton);
        Click(HotReloadButton);
        File.WriteAllText(finishBuildPath, string.Empty);
        ShowUntil(() => CountEvents() == 3);

        Assert.Equal(["build", "built", "start"], File.ReadAllLines(EventsPath));
        Assert.Equal(0, Log.GetCount(LogLevel.Warning));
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
        string arguments,
        bool hasWindow,
        bool isRecordingOrReplaying,
        string? buildArguments = null)
    {
        File.WriteAllText(LayoutPath, "window bottom open 0 0 Assets\n");
        File.WriteAllText(BuildAssetyardPath, buildArguments ?? "true");
        File.WriteAllText(WatchAssetsPath, arguments);
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        SetGameState(hasWindow, isRecordingOrReplaying);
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
