// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiBadgeTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int BadgeHeight = 16;
    private const int DotSize = 8;
    private const int CornerOffset = 6;
    private const int TitleRoom = 30;
    private const int BlendedEdges = 2;
    private const int BlendedEdge = 1;
    private const int BeforeTheBadge = 3;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public EditorUiBadgeTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAHeader_WhenABadgeIsAdded_ThenItIsAfterTheTitleInItsStatusColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var pixels = ShowHeader(3, EditorUiBadgeStatus.Error);

        var badge = FindBounds(pixels, UiColors.Error);
        var header = FindRun(
            pixels,
            badge.Left - BeforeTheBadge,
            badge.Top,
            UiColors.BackgroundRaised);
        Assert.Equal(BadgeHeight - BlendedEdges, badge.Bottom - badge.Top + 1);
        Assert.Equal(header.Top + header.Bottom, badge.Top + badge.Bottom);
        Assert.InRange(badge.Left, (int)WindowOptions.Position.X + TitleRoom, Size / 2);
    }

    [Fact]
    public void GivenAButton_WhenABadgeIsAdded_ThenItIsAtTheButtonsTopRightCorner()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Button("Go"u8, new EditorUiButtonOptions { Kind = EditorUiButtonKind.Primary });
        EditorUi.Badge(1, EditorUiBadgeStatus.Success);
        EditorUi.EndWindow();

        var pixels = DrawAndRead();

        var button = FindBounds(pixels, UiColors.Accent);
        var badge = FindBounds(pixels, UiColors.Success);
        Assert.Equal(button.Right + CornerOffset, badge.Right + BlendedEdge);
        Assert.Equal(button.Top - CornerOffset, badge.Top - BlendedEdge);
    }

    [Fact]
    public void GivenACountOfZero_WhenABadgeIsShown_ThenNothingIsDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var pixels = ShowHeader(0, EditorUiBadgeStatus.Error);

        Assert.Equal(-1, FindBounds(pixels, UiColors.Error).Left);
    }

    [Fact]
    public void GivenACountAboveNinetyNine_WhenABadgeIsShown_ThenItShowsNinetyNineAndAPlus()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var ninetyNine = FindBounds(ShowHeader(99, EditorUiBadgeStatus.Warning), UiColors.Warning);
        var hundred = FindBounds(ShowHeader(100, EditorUiBadgeStatus.Warning), UiColors.Warning);
        var thousand = FindBounds(ShowHeader(1000, EditorUiBadgeStatus.Warning), UiColors.Warning);

        Assert.True(hundred.Right - hundred.Left > ninetyNine.Right - ninetyNine.Left);
        Assert.Equal(hundred.Right - hundred.Left, thousand.Right - thousand.Left);
    }

    [Fact]
    public void WhenANeutralBadgeIsShown_ThenItIsInTheTextColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var neutral = FindBounds(ShowHeader(5, EditorUiBadgeStatus.Neutral), UiColors.Text);

        Assert.Equal(BadgeHeight - BlendedEdges, neutral.Bottom - neutral.Top + 1);
    }

    [Fact]
    public void WhenABadgeDotIsShown_ThenItIsADotWithoutANumber()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        var dot = FindBounds(ShowHeaderWithADot(), UiColors.Warning);

        Assert.Equal(DotSize - BlendedEdges, dot.Bottom - dot.Top + 1);
        Assert.Equal(DotSize - BlendedEdges, dot.Right - dot.Left + 1);
    }

    [Fact]
    public void GivenNoWidget_WhenABadgeIsAdded_ThenItIsAProblem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.Badge(1);
        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("goes after the widget", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAWidgetWithABadge_WhenASecondIsAdded_ThenItIsAProblem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUiTestFrame.ShowCollapsedPanel("Header"u8);
        EditorUi.Badge(1);

        EditorUi.BadgeDot(EditorUiBadgeStatus.Error);
        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("a widget has one badge", StringComparison.Ordinal));
    }

    private static (int Left, int Top, int Right, int Bottom) FindBounds(uint[] pixels, Vector4 color)
    {
        var expected = (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
        var bounds = (Left: -1, Top: -1, Right: -1, Bottom: -1);
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                if ((pixels[(y * Size) + x] & 0xFFFFFF) != expected)
                {
                    continue;
                }

                bounds = bounds.Left < 0
                    ? (x, y, x, y)
                    : (Math.Min(bounds.Left, x), bounds.Top, Math.Max(bounds.Right, x), y);
            }
        }

        return bounds;
    }

    private static (int Top, int Bottom) FindRun(
        uint[] pixels,
        int x,
        int y,
        Vector4 color)
    {
        var expected = (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
        var top = y;
        while (top > 0 && (pixels[((top - 1) * Size) + x] & 0xFFFFFF) == expected)
        {
            top--;
        }

        var bottom = y;
        while (bottom < Size - 1 && (pixels[((bottom + 1) * Size) + x] & 0xFFFFFF) == expected)
        {
            bottom++;
        }

        return (top, bottom);
    }

    private uint[] ShowHeader(int count, EditorUiBadgeStatus status)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUiTestFrame.ShowCollapsedPanel("Hh"u8);
        EditorUi.Badge(count, status);
        EditorUi.EndWindow();
        return DrawAndRead();
    }

    private uint[] ShowHeaderWithADot()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUiTestFrame.ShowCollapsedPanel("Hh"u8);
        EditorUi.BadgeDot(EditorUiBadgeStatus.Warning);
        EditorUi.EndWindow();
        return DrawAndRead();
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
        Assert.False(EditorUi.Initialize().IsError);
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
