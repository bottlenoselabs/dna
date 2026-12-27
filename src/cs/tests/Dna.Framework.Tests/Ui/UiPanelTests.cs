// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiPanelTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly float[] PlotValues = [1, 2];

    private static readonly UiPanelOptions PaddedPanel = new()
    {
        IsPadded = true
    };

    private static readonly UiPanelOptions CollapsiblePanel = new()
    {
        IsCollapsible = true
    };

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public UiPanelTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAPanelThatIsNotCollapsible_WhenItsHeaderIsClicked_ThenItStaysOpen()
    {
        InitializeOrSkip();
        _ = ShowPanel(out var header);

        Click(header.Position + (header.Size / 2));

        Assert.True(ShowPanel(out _));
        Assert.True(ShowPanel(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACollapsiblePanel_WhenItIsFirstShown_ThenItIsOpen()
    {
        InitializeOrSkip();
        BeginFrame();

        var isOpen = Ui.BeginPanel("Open"u8, CollapsiblePanel);
        if (isOpen)
        {
            Ui.EndPanel();
        }

        Ui.EndWindow();

        Assert.True(isOpen);
    }

    [Fact]
    public void GivenAPanelThatIsCollapsedAtFirst_WhenItIsFirstShown_ThenItIsCollapsed()
    {
        InitializeOrSkip();
        BeginFrame();

        var isCollapsedOpen = UiTestFrame.ShowCollapsedPanel("Collapsed"u8);
        Ui.EndWindow();

        Assert.False(isCollapsedOpen);
    }

    [Fact]
    public void GivenAPaddedPanel_WhenAWidgetIsShownInside_ThenItIsInsetByThePadding()
    {
        InitializeOrSkip();
        BeginFrame();

        _ = Ui.BeginPanel("Panel"u8, PaddedPanel);
        var header = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.Separator();
        var inside = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndPanel();
        Ui.Separator();
        var after = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndWindow();

        Assert.Equal(header.Position.X + UiSizes.Space3, inside.Position.X);
        Assert.Equal(header.Position.X + header.Size.X - UiSizes.Space3, inside.Position.X + inside.Size.X);
        Assert.Equal(header.Position.Y + header.Size.Y + UiSizes.Space3, inside.Position.Y);
        Assert.Equal(header.Position.X, after.Position.X);
        Assert.Equal(header.Size.X, after.Size.X);
        Assert.Equal(inside.Position.Y + inside.Size.Y + UiSizes.Space3 + UiSizes.Space1, after.Position.Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPaddedPanel_WhenAWidgetWiderThanItIsShownInside_ThenThePaddingIsKeptRightOfIt()
    {
        InitializeOrSkip();
        BeginFrame();
        var plotOptions = new UiPlotOptions
        {
            Size = new Vector2(WindowOptions.Size.X * 2, UiSizes.HeaderHeight)
        };

        _ = Ui.BeginPanel("Panel"u8, PaddedPanel);
        Ui.Plot("Wide"u8, PlotValues, plotOptions);
        var plot = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndPanel();
        var contentRight = Ui.State.WindowLayout.ContentMax.X;
        Ui.EndWindow();

        Assert.Equal(plot.Position.X + plot.Size.X + UiSizes.Space3, contentRight);
    }

    [Fact]
    public void GivenAWidgetWiderThanAPaddedPanel_WhenThePanelIsShownAfterIt_ThenTheContentKeepsItsWidth()
    {
        InitializeOrSkip();
        BeginFrame();
        var plotOptions = new UiPlotOptions
        {
            Size = new Vector2(WindowOptions.Size.X * 2, UiSizes.HeaderHeight)
        };

        Ui.Plot("Wide"u8, PlotValues, plotOptions);
        var plot = Ui.State.WindowLayout.LastItem.Rectangle;
        _ = Ui.BeginPanel("Panel"u8, PaddedPanel);
        Ui.Separator();
        Ui.EndPanel();
        var contentRight = Ui.State.WindowLayout.ContentMax.X;
        Ui.EndWindow();

        Assert.Equal(plot.Position.X + plot.Size.X, contentRight);
    }

    [Fact]
    public void GivenAPanelThatIsNotPadded_WhenAWidgetIsShownInside_ThenItIsNotInset()
    {
        InitializeOrSkip();
        BeginFrame();

        _ = Ui.BeginPanel("Panel"u8);
        var header = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.Separator();
        var inside = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndPanel();
        Ui.EndWindow();

        Assert.Equal(header.Position.X, inside.Position.X);
        Assert.Equal(header.Size.X, inside.Size.X);
        Assert.Equal(header.Position.Y + header.Size.Y + UiSizes.Space1, inside.Position.Y);
    }

    [Fact]
    public void GivenNoOpenPanel_WhenAPanelIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();

        Ui.EndPanel();
        Ui.EndWindow();

        Assert.Contains("Ui.EndPanel was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenPanel_WhenItsWindowIsEnded_ThenItIsAProblemThatTheNextFrameDoesNotHave()
    {
        InitializeOrSkip();
        BeginFrame();
        _ = Ui.BeginPanel("Panel"u8, PaddedPanel);
        Ui.EndWindow();
        Assert.Contains("needs a Ui.EndPanel", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);

        BeginFrame();
        _ = Ui.BeginPanel("Panel"u8, PaddedPanel);
        Ui.EndPanel();
        Ui.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.Equal(0, Ui.State.Panels.Count);
    }

    [Fact]
    public void GivenAsManyPanelsInEachOtherAsTheUiHolds_WhenAnotherBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();
        for (var i = 0; i < Ui.MaximumPanelDepth; i++)
        {
            Assert.True(Ui.BeginPanel("Panel"u8));
        }

        Assert.Empty(LogMessages.Messages);
        Assert.False(Ui.BeginPanel("Panel"u8));

        Assert.Contains("Ui.BeginPanel was called", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenPanel_WhenTheUiStartsAgain_ThenItIsInNoPanel()
    {
        InitializeOrSkip();
        BeginFrame();
        Assert.True(Ui.BeginPanel("Panel"u8));

        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);

        Assert.True(Ui.State.Panels.IsEmpty);
    }

    [Fact]
    public void GivenAPanelInAPanel_WhenItIsDrawn_ThenItsCornersAreSquare()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        BeginFrame();
        _ = Ui.BeginPanel("Outer"u8);
        var outer = Ui.State.WindowLayout.LastItem.Rectangle;
        _ = Ui.BeginPanel("Inner"u8);
        var inner = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndPanel();
        Ui.EndPanel();
        Ui.EndWindow();

        var pixels = DrawAndRead();

        Assert.False(IsColor(pixels, outer.Position, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, inner.Position, UiColors.BackgroundRaised));
    }

    private static bool ShowPanel(out UiRectangle header)
    {
        BeginFrame();
        var isOpen = Ui.BeginPanel("Panel"u8);
        header = Ui.State.WindowLayout.LastItem.Rectangle;
        if (isOpen)
        {
            Ui.EndPanel();
        }

        Ui.EndWindow();
        return isOpen;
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

    private static void BeginFrame()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
    }

    private static bool IsColor(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var expected = (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
        var index = ((int)position.Y * Size) + (int)position.X;
        return (pixels[index] & 0xFFFFFF) == expected;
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
