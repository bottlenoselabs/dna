// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorHotReloadTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);
    private static readonly Vector2 HotReloadButton = new(24, 716);
    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly string WatchAssetsPath = Path.Combine(AppContext.BaseDirectory, "WatchAssets.txt");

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
        File.WriteAllText(WatchAssetsPath, _watchAssets);
        File.Delete(LayoutPath);
        _folder.Delete(true);
    }

    [Fact]
    public void TheBuildWritesTheCommandThatWatchesTheGamesAssets()
    {
        var arguments = _watchAssets.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(["run", "--project"], arguments[1..3]);
        Assert.True(File.Exists(arguments[3]));
        Assert.Equal(["--", "watch"], arguments[6..8]);
        Assert.True(Directory.Exists(Path.Combine(arguments[8], "Assets", "Raw")));
        Assert.Equal(["--gpu-api", GpuDevice.Api.ToString(), "--until-input-ends"], arguments[9..12]);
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
        StartOrSkip("dna-no-such-program", true, false);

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

    private static void SetGameState(bool hasWindow, bool isRecordingOrReplaying)
    {
        unsafe
        {
            var state = Memory.GetPluginState<GamePluginState>("Game"u8, out _);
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
        bool isRecordingOrReplaying)
    {
        File.WriteAllText(LayoutPath, "window bottom open 0 0 Assets\n");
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
