// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiTimelineTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const int FramesPerSecond = 10;
    private const float Tolerance = 0.0001f;
    private const int KeyReach = 10;

    private static readonly Vector2 Outside = new(500, 500);

    private static readonly StudioUiTimelineOptions TimelineOptions = new()
    {
        DurationSeconds = 1,
        FramesPerSecond = FramesPerSecond
    };

    private static readonly float[] BodyKeys = [0, 0.5f];
    private static readonly float[] ArmKeys = [0.25f, 1];

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private UiRectangle _box;
    private UiRectangle _after;
    private float _keysLeft;
    private float _keysWidth;
    private float _seconds;
    private int _selectedTrack = -1;
    private int _selectedKey = -1;

    public StudioUiTimelineTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenTwoTracks_WhenTheirTimelineIsShown_ThenItIsARulerAndARowForEachTrack()
    {
        InitializeOrSkip();
        Show();
        Assert.Equal(UiSizes.RowHeight, _box.Size.Y);

        Show();

        Assert.Equal(3 * UiSizes.RowHeight, _box.Size.Y);
        Assert.Equal(StudioUi.State.WindowLayout.ContentWidth, _box.Size.X);
        Assert.Equal(_box.Position.Y + _box.Size.Y + UiSizes.Space1, _after.Position.Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATimeline_WhenTheMouseIsDraggedOnItsRuler_ThenItScrubsToTheFrameUnderTheMouse()
    {
        InitializeOrSkip();
        Show();
        Show();

        Send(InputEventType.MouseMove, OnRuler(0.31f));
        Send(InputEventType.MouseButtonDown, OnRuler(0.31f));
        Show();
        Assert.Equal(0.3f, _seconds, Tolerance);

        Send(InputEventType.MouseMove, OnRuler(0.68f));
        Show();
        Assert.Equal(0.7f, _seconds, Tolerance);

        Send(InputEventType.MouseButtonUp, OnRuler(0.68f));
        Show();
        Send(InputEventType.MouseMove, OnRuler(0.1f));
        Show();

        Assert.Equal(0.7f, _seconds, Tolerance);
    }

    [Fact]
    public void GivenATimeline_WhenTheMouseIsPressedOnALane_ThenItScrubsToo()
    {
        InitializeOrSkip();
        Show();
        Show();

        Send(InputEventType.MouseMove, OnTrack(0, 0.8f));
        Send(InputEventType.MouseButtonDown, OnTrack(0, 0.8f));
        Show();
        Show();

        Assert.Equal(0.8f, _seconds, Tolerance);
    }

    [Fact]
    public void GivenATimeline_WhenTheMouseIsDraggedBeyondItsEnds_ThenItStopsAtThem()
    {
        InitializeOrSkip();
        Show();
        Show();

        Send(InputEventType.MouseMove, OnRuler(0.5f));
        Send(InputEventType.MouseButtonDown, OnRuler(0.5f));
        Show();
        Send(InputEventType.MouseMove, OnRuler(2));
        Show();
        Assert.Equal(1, _seconds, Tolerance);

        Send(InputEventType.MouseMove, OnRuler(-1));
        Show();

        Assert.Equal(0, _seconds, Tolerance);
    }

    [Fact]
    public void GivenATimeline_WhenAKeyIsClicked_ThenItIsSelectedWithoutScrubbing()
    {
        InitializeOrSkip();
        Show();
        Show();

        Click(OnTrack(1, ArmKeys[0]));
        Show();
        Show();

        Assert.Equal(1, _selectedTrack);
        Assert.Equal(0, _selectedKey);
        Assert.Equal(0, _seconds);
    }

    [Fact]
    public void GivenAFocusedTimeline_WhenItsKeysArePressed_ThenArrowsMoveAFrameWithShiftTenAndHomeAndEndJump()
    {
        InitializeOrSkip();
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();

        Press(Key.RightArrow);
        Assert.Equal(0.1f, _seconds, Tolerance);

        Hold(Key.LeftShift, true);
        Press(Key.RightArrow);
        Hold(Key.LeftShift, false);
        Assert.Equal(1, _seconds, Tolerance);

        Press(Key.LeftArrow);
        Assert.Equal(0.9f, _seconds, Tolerance);

        Press(Key.Home);
        Assert.Equal(0, _seconds);

        Press(Key.End);
        Assert.Equal(1, _seconds);
    }

    [Fact]
    public void GivenASelectedKey_WhenItsTimelineIsDrawn_ThenItAndThePlayheadAreInTheAccentColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _seconds = 0.7f;
        _selectedTrack = 0;
        _selectedKey = 1;
        Show();
        Show();

        var pixels = DrawAndRead();

        var playhead = OnTrack(1, 0.7f);
        var lane = OnTrack(1, 0.6f);
        Assert.Equal(ToPixel(UiColors.Accent), pixels[((int)playhead.Y * Size) + (int)playhead.X] & 0xFFFFFF);
        Assert.Equal(ToPixel(UiColors.BackgroundViewport), pixels[((int)lane.Y * Size) + (int)lane.X] & 0xFFFFFF);
        Assert.True(CountAccent(pixels, OnTrack(0, BodyKeys[1])) > 0);
        Assert.Equal(0, CountAccent(pixels, OnTrack(1, ArmKeys[0])));
    }

    [Fact]
    public void GivenAnOpenTimeline_WhenAWidgetIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(StudioUi.BeginTimeline("Clip"u8, ref _seconds, TimelineOptions));

        _ = StudioUi.Button("Button"u8);
        StudioUi.EndTimeline();
        StudioUi.EndWindow();

        Assert.Contains("where only StudioUi.TimelineTrack and StudioUi.TimelineKey go", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimelineWithoutATrack_WhenAKeyIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(StudioUi.BeginTimeline("Clip"u8, ref _seconds, TimelineOptions));

        _ = StudioUi.TimelineKey(0, false);
        StudioUi.EndTimeline();
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.TimelineKey goes after an StudioUi.TimelineTrack", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenATrackIsAddedOutsideATimeline_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));

        StudioUi.TimelineTrack("Body"u8);
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.TimelineTrack goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimeline_WhenAnotherBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(StudioUi.BeginTimeline("Outer"u8, ref _seconds, TimelineOptions));

        Assert.False(StudioUi.BeginTimeline("Inner"u8, ref _seconds, TimelineOptions));
        StudioUi.EndTimeline();
        StudioUi.EndWindow();

        Assert.Contains("a timeline can't be inside a timeline", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenATimelineEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));

        StudioUi.EndTimeline();
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.EndTimeline was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenTimeline_WhenItsWindowEnds_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(StudioUi.BeginTimeline("Clip"u8, ref _seconds, TimelineOptions));
        StudioUi.TimelineTrack("Body"u8);

        StudioUi.EndWindow();

        Assert.Contains("StudioUi.BeginTimeline needs an StudioUi.EndTimeline", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(0u, StudioUi.State.Timeline.Id);
    }

    private static uint ToPixel(Vector4 color)
    {
        return (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
    }

    private static int CountAccent(uint[] pixels, Vector2 key)
    {
        var count = 0;
        for (var x = (int)key.X - KeyReach; x <= (int)key.X + KeyReach; x++)
        {
            if ((pixels[((int)key.Y * Size) + x] & 0xFFFFFF) == ToPixel(UiColors.Accent))
            {
                count++;
            }
        }

        return count;
    }

    private static void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Send(InputEventType.MouseButtonDown, position);
        Send(InputEventType.MouseButtonUp, position);
    }

    private static void Send(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void Hold(Key key, bool isDown)
    {
        var inputEvent = new InputEvent
        {
            Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
            Key = key,
            MousePosition = Outside
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static StudioUiWindowOptions WindowOptions()
    {
        return new StudioUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(400, 300)
        };
    }

    private static void ShowTrack(
        ReadOnlySpan<byte> label,
        int track,
        float[] keys,
        ref int selectedTrack,
        ref int selectedKey)
    {
        StudioUi.TimelineTrack(label);
        for (var i = 0; i < keys.Length; i++)
        {
            if (StudioUi.TimelineKey(keys[i], track == selectedTrack && i == selectedKey))
            {
                selectedTrack = track;
                selectedKey = i;
            }
        }
    }

    private Vector2 OnRuler(float seconds)
    {
        return new Vector2(_keysLeft + (seconds * _keysWidth), _box.Position.Y + (UiSizes.RowHeight / 2));
    }

    private Vector2 OnTrack(int track, float seconds)
    {
        var top = _box.Position.Y + ((track + 1) * UiSizes.RowHeight);
        return new Vector2(MathF.Round(_keysLeft + (seconds * _keysWidth)), top + (UiSizes.RowHeight / 2));
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions()));
        if (StudioUi.BeginTimeline("Clip"u8, ref _seconds, TimelineOptions))
        {
            _box = StudioUi.State.Timeline.Box;
            _keysLeft = StudioUi.State.Timeline.KeysLeft;
            _keysWidth = StudioUi.State.Timeline.KeysWidth;
            ShowTrack(
                "Body"u8,
                0,
                BodyKeys,
                ref _selectedTrack,
                ref _selectedKey);
            ShowTrack(
                "Arm"u8,
                1,
                ArmKeys,
                ref _selectedTrack,
                ref _selectedKey);
            StudioUi.EndTimeline();
        }

        StudioUi.Text("After"u8);
        _after = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndWindow();
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
