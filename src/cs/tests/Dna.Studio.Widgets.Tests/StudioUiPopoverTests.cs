// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiPopoverTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const float PopupGap = 2;
    private const float PopoverPadding = UiSizes.Space3;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(300, 300)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private UiRectangle _trigger;
    private UiRectangle _first;
    private UiRectangle _second;
    private UiRectangle _after;
    private bool _isOpen;
    private bool _isInfoOpen;
    private bool _isFirstOn;
    private bool _isSecondOn;
    private bool _isAfterClicked;

    public StudioUiPopoverTests()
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
    public void WhenTheTriggerIsClickedTwice_ThenThePopoverOpensUnderItAndCloses()
    {
        InitializeOrSkip();
        Open();

        var top = _trigger.Position.Y + _trigger.Size.Y + PopupGap + UiSizes.BorderWidth + PopoverPadding;
        Assert.Equal(top, _first.Position.Y);
        Assert.Equal(_trigger.Position.X + UiSizes.BorderWidth + PopoverPadding, _first.Position.X);
        Assert.Equal(_first.Position.Y + _first.Size.Y + UiSizes.Space1, _second.Position.Y);
        ref readonly var popover = ref StudioUi.State.Windows[0];
        Assert.Equal(_second.Position.Y + _second.Size.Y + PopoverPadding, popover.Position.Y + popover.Size.Y);

        Click(Middle(_trigger));
        Show();
        Show();

        Assert.False(_isOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenAControlInItIsClicked_ThenTheControlChangesAndThePopoverStaysOpen()
    {
        InitializeOrSkip();
        Open();

        Click(Middle(_first));
        Show();
        Show();

        Assert.True(_isFirstOn);
        Assert.True(_isOpen);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenAButtonOutsideOfItIsClicked_ThenTheButtonIsClickedAndThePopoverCloses()
    {
        InitializeOrSkip();
        Open();

        Click(Middle(_after));
        Show();
        Assert.True(_isAfterClicked);
        Show();

        Assert.False(_isOpen);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenEscapeIsPressed_ThenItCloses()
    {
        InitializeOrSkip();
        Open();

        Assert.True(Down(Key.Escape));
        Show();

        Assert.False(_isOpen);
    }

    [Fact]
    public void GivenAPopoverOpenedWithAClick_WhenEnterIsPressed_ThenItDoesNothingWithoutFocus()
    {
        InitializeOrSkip();
        Open();

        Assert.False(Down(Key.Enter));
        Show();

        Assert.False(_isFirstOn);
        Assert.False(_isSecondOn);
    }

    [Fact]
    public void GivenAClosedPopoverWithNothingToFocus_WhenEnterIsPressedInTheNextOne_ThenItDoesNothing()
    {
        InitializeOrSkip();
        Show();
        for (var i = 0; i < 5; i++)
        {
            Assert.True(Down(Key.Tab));
            Show();
        }

        Assert.True(Down(Key.Enter));
        Show();
        Assert.True(_isInfoOpen);
        Assert.True(Down(Key.Escape));
        Show();
        Assert.False(_isInfoOpen);
        Send(InputEventType.MouseButtonDown, Outside);
        Send(InputEventType.MouseButtonUp, Outside);
        Show();
        Open();

        _ = Down(Key.Enter);
        Show();

        Assert.False(_isFirstOn);
    }

    [Fact]
    public void GivenAPopoverOpenedWithEnter_WhenEnterIsPressedAgain_ThenItsFirstControlChanges()
    {
        InitializeOrSkip();
        OpenWithKeys();

        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isFirstOn);
        Assert.False(_isSecondOn);
    }

    [Fact]
    public void GivenAPopoverOpenedWithEnter_WhenTabIsPressed_ThenFocusGoesRoundItsControls()
    {
        InitializeOrSkip();
        OpenWithKeys();

        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Enter));
        Show();
        Assert.True(_isSecondOn);
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isFirstOn);
        Assert.True(_isOpen);
        Assert.False(_isAfterClicked);
    }

    [Fact]
    public void GivenAPopoverOpenedWithEnter_WhenEscapeIsPressed_ThenFocusGoesBackToTheTrigger()
    {
        InitializeOrSkip();
        OpenWithKeys();

        Assert.True(Down(Key.Escape));
        Show();
        Assert.False(_isOpen);
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isOpen);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenItIsDrawn_ThenItsTriggerIsOn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        Show();
        Show();
        var closed = DrawAndRead();
        Open();
        Send(InputEventType.MouseMove, Outside);
        Show();

        var open = DrawAndRead();

        var inside = _trigger.Position + new Vector2(2, _trigger.Size.Y / 2);
        var pixel = ((int)inside.Y * Size) + (int)inside.X;
        Assert.Equal(ToPixel(UiColors.BackgroundRaised), closed[pixel] & 0xFFFFFF);
        Assert.True(Brightness(open[pixel]) > Brightness(ToPixel(UiColors.Divider)));
    }

    [Fact]
    public void GivenNoWindow_WhenAPopoverBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);

        Assert.False(StudioUi.BeginPopover("Filters"u8, UiIcon.Filter));

        Assert.Contains("StudioUi.BeginPopover goes in a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenPopover_WhenAnotherBeginsInsideOfIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        Open();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        Assert.True(StudioUi.BeginPopover("Filters"u8, UiIcon.Filter));

        Assert.False(StudioUi.BeginPopover("More"u8, UiIcon.More));
        StudioUi.EndPopover();
        StudioUi.EndWindow();

        Assert.Contains("not in a popover", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoPopover_WhenAPopoverIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));

        StudioUi.EndPopover();
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.EndPopover was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
    }

    private static int Brightness(uint pixel)
    {
        return (int)(pixel & 0xFF) + (int)((pixel >> 8) & 0xFF) + (int)((pixel >> 16) & 0xFF);
    }

    private static uint ToPixel(Vector4 color)
    {
        return (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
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

    private void Open()
    {
        Show();
        Click(Middle(_trigger));
        Show();
        Show();
        Assert.True(_isOpen);
    }

    private void OpenWithKeys()
    {
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Enter));
        Show();
        Show();
        Assert.True(_isOpen);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _ = StudioUi.Button("Before"u8);
        _isOpen = StudioUi.BeginPopover("Filters"u8, UiIcon.Filter);
        _trigger = StudioUi.State.WindowLayout.LastItem.Rectangle;
        if (_isOpen)
        {
            _ = StudioUi.Checkbox("First"u8, ref _isFirstOn);
            _first = StudioUi.State.PopupLayout.LastItem.Rectangle;
            _ = StudioUi.Checkbox("Second"u8, ref _isSecondOn);
            _second = StudioUi.State.PopupLayout.LastItem.Rectangle;
            StudioUi.EndPopover();
        }

        StudioUi.SameLine();
        _isAfterClicked = StudioUi.Button("After"u8);
        _after = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.SameLine();
        _isInfoOpen = StudioUi.BeginPopover("Info"u8, UiIcon.Info);
        if (_isInfoOpen)
        {
            StudioUi.Text("Nothing to focus"u8);
            StudioUi.EndPopover();
        }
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
