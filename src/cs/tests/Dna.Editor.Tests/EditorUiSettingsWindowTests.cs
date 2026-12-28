// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorUiSettingsWindowTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly Vector2 ResetButton = new(1420, 112);

    private GameClock _clock = new(60);
    private Plugin _editor;

    public void Dispose()
    {
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        Ui.Settings = UiSettings.CreateDefault();
        File.Delete(LayoutPath);
    }

    [Fact]
    public void GivenChangedSettings_WhenResetIsClicked_ThenTheDesignsSizesAndColorsAreBack()
    {
        StartOrSkip();
        Ui.Settings.LabelGap += 1;
        Ui.Settings.Colors.Accent = Vector4.One;
        Show(2);

        Handle(InputEventType.MouseMove);
        Show(2);
        Handle(InputEventType.MouseButtonDown);
        Show(1);
        Handle(InputEventType.MouseButtonUp);
        Show(1);

        Assert.Equal(UiSettings.CreateDefault(), Ui.Settings);
    }

    [Fact]
    public void GivenChangedSettings_WhenTheyAreShown_ThenNoGarbageIsMade()
    {
        StartOrSkip();
        Ui.Settings.LabelGap += 1;
        Ui.Settings.Colors.Accent = Vector4.One;
        Show(2);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Show(10);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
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

    private static void Handle(InputEventType type)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = ResetButton
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private void StartOrSkip()
    {
        File.WriteAllText(LayoutPath, "window right open 0 0 Ui Settings\n");
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        var show = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        Assert.True(_editor.HandleEvent(show));
    }
}
