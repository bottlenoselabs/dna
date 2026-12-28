// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTreeRowTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int TrailingRoom = 40;
    private const int TrailingGap = 4;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly Vector2 Outside = new(250, 250);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public EditorUiTreeRowTests()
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
    public void GivenANewBranch_WhenItIsClickedTwice_ThenItStartsClosedThenOpensAndCloses()
    {
        InitializeOrSkip();
        Assert.False(ShowBranch(out var row));

        Click(row.Position + (row.Size / 2));
        Assert.True(ShowBranch(out _));
        Assert.True(ShowBranch(out _));
        Click(row.Position + (row.Size / 2));

        Assert.False(ShowBranch(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenALeaf_WhenItIsClicked_ThenItSaysSoOnce()
    {
        InitializeOrSkip();
        Assert.False(ShowLeaf(out var row));

        Click(row.Position + (row.Size / 2));

        Assert.True(ShowLeaf(out _));
        Assert.False(ShowLeaf(out _));
    }

    [Fact]
    public void GivenAFocusedBranch_WhenRightAndLeftArePressed_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        _ = ShowBranch(out _);
        Assert.True(Down(Key.Tab));
        _ = ShowBranch(out _);
        Assert.True(Down(Key.Tab));
        Assert.False(ShowBranch(out _));

        Assert.True(Down(Key.RightArrow));
        Assert.True(ShowBranch(out _));
        Assert.True(Down(Key.LeftArrow));

        Assert.False(ShowBranch(out _));
    }

    [Fact]
    public void GivenABranch_WhenItOpens_ThenRowsUnderItSpanItsWidthAndWhatIsUnderItIsIndented()
    {
        InitializeOrSkip();
        Assert.False(ShowBranchWithALeaf(out var branch, out _, out _));
        Click(branch.Position + (branch.Size / 2));

        Assert.True(ShowBranchWithALeaf(out branch, out var leaf, out var inside));

        Assert.Equal(branch.Position.X, leaf.Position.X);
        Assert.Equal(branch.Size.X, leaf.Size.X);
        Assert.Equal(branch.Position.X + UiSizes.Space4, inside.Position.X);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATreeInAPanel_WhenItsBranchOpens_ThenItStartsALevelInAndItsRowsSpanThePanel()
    {
        InitializeOrSkip();
        Assert.False(ShowBranchInAPanel(out var header, out var branch, out _));
        Click(branch.Position + (branch.Size / 2));

        Assert.True(ShowBranchInAPanel(out header, out branch, out var inside));

        Assert.Equal(header.Position.X, branch.Position.X);
        Assert.Equal(header.Size.X, branch.Size.X);
        Assert.Equal(header.Position.X + (UiSizes.Space4 * 2), inside.Position.X);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenBranchesWithTheSameLabelUnderTwoBranches_WhenOneIsClicked_ThenOnlyThatOneOpens()
    {
        InitializeOrSkip();
        _ = ShowTwoBranches(out var first, out var second, out _);
        Click(first.Position + (first.Size / 2));
        _ = ShowTwoBranches(out _, out second, out _);
        Click(second.Position + (second.Size / 2));
        _ = ShowTwoBranches(out _, out _, out var inner);

        Click(inner[1].Position + (inner[1].Size / 2));
        Assert.Equal(2, ShowTwoBranches(out _, out _, out _));

        Assert.Equal(2, ShowTwoBranches(out _, out _, out _));
    }

    [Fact]
    public void GivenASelectedRow_WhenItIsDrawn_ThenOnlyItIsFilledWithTheToggleColor()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        BeginFrame();
        var options = new EditorUiTreeRowOptions
        {
            IsSelected = true
        };
        _ = EditorUi.TreeRow("Selected"u8, options);
        var selected = EditorUi.State.WindowLayout.LastItem.Rectangle;
        _ = EditorUi.TreeRow("Other"u8);
        var other = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndWindow();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, selected.Position + new Vector2(selected.Size.X / 2, 2), UiColors.ToggleOn));
        Assert.False(IsColor(pixels, other.Position + new Vector2(other.Size.X / 2, 2), UiColors.ToggleOn));
    }

    [Fact]
    public void GivenARowWithATrailingText_WhenItIsDrawn_ThenTheTextIsAtItsRightEnd()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        BeginFrame();
        var options = new EditorUiTreeRowOptions
        {
            Trailing = "123"u8
        };
        _ = EditorUi.TreeRow("Row"u8, options);
        var row = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndWindow();

        var pixels = DrawAndRead();

        var right = (int)(row.Position.X + row.Size.X);
        Assert.True(HasInk(pixels, row, right - TrailingRoom, right));
        Assert.False(HasInk(pixels, row, right - TrailingGap, right));
    }

    [Fact]
    public void WhenATreeRowEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();

        EditorUi.EndTreeRow();
        EditorUi.EndWindow();

        Assert.Contains("EditorUi.EndTreeRow was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABranchThatWasNotEnded_WhenTheNextFrameIsShown_ThenItDoesNotHaveTheProblem()
    {
        InitializeOrSkip();
        Assert.False(ShowBranch(out var row));
        Click(row.Position + (row.Size / 2));
        BeginFrame();
        Assert.True(EditorUi.BeginTreeRow("Branch"u8));
        EditorUi.EndWindow();
        Assert.Contains("needs an EditorUi.EndTreeRow", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);

        Assert.True(ShowBranch(out var again));

        Assert.Single(LogMessages.Messages);
        Assert.Equal(row.Position, again.Position);
    }

    private static bool ShowBranch(out UiRectangle row)
    {
        BeginFrame();
        var isOpen = EditorUi.BeginTreeRow("Branch"u8);
        row = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (isOpen)
        {
            EditorUi.EndTreeRow();
        }

        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowBranchInAPanel(
        out UiRectangle header,
        out UiRectangle branch,
        out UiRectangle inside)
    {
        BeginFrame();
        Assert.True(EditorUi.BeginPanel("Panel"u8));
        header = EditorUi.State.WindowLayout.LastItem.Rectangle;
        var isOpen = EditorUi.BeginTreeRow("Branch"u8);
        branch = EditorUi.State.WindowLayout.LastItem.Rectangle;
        inside = default;
        if (isOpen)
        {
            EditorUi.Separator();
            inside = EditorUi.State.WindowLayout.LastItem.Rectangle;
            EditorUi.EndTreeRow();
        }

        EditorUi.EndPanel();
        EditorUi.EndWindow();
        return isOpen;
    }

    private static bool ShowLeaf(out UiRectangle row)
    {
        BeginFrame();
        var isClicked = EditorUi.TreeRow("Leaf"u8);
        row = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndWindow();
        return isClicked;
    }

    private static bool ShowBranchWithALeaf(
        out UiRectangle branch,
        out UiRectangle leaf,
        out UiRectangle inside)
    {
        BeginFrame();
        var isOpen = EditorUi.BeginTreeRow("Branch"u8);
        branch = EditorUi.State.WindowLayout.LastItem.Rectangle;
        leaf = default;
        inside = default;
        if (isOpen)
        {
            _ = EditorUi.TreeRow("Leaf"u8);
            leaf = EditorUi.State.WindowLayout.LastItem.Rectangle;
            EditorUi.Separator();
            inside = EditorUi.State.WindowLayout.LastItem.Rectangle;
            EditorUi.EndTreeRow();
        }

        EditorUi.EndWindow();
        return isOpen;
    }

    private static int ShowTwoBranches(
        out UiRectangle first,
        out UiRectangle second,
        out UiRectangle[] inner)
    {
        BeginFrame();
        inner = new UiRectangle[2];
        var opened = ShowBranchInABranch(
            "First"u8,
            1,
            out first,
            ref inner[0]);
        opened += ShowBranchInABranch(
            "Second"u8,
            2,
            out second,
            ref inner[1]);
        EditorUi.EndWindow();
        return opened;
    }

    private static int ShowBranchInABranch(
        ReadOnlySpan<byte> label,
        int number,
        out UiRectangle branch,
        ref UiRectangle inner)
    {
        var isOpen = EditorUi.BeginTreeRow(label);
        branch = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (!isOpen)
        {
            return 0;
        }

        var isInnerOpen = EditorUi.BeginTreeRow("Same"u8);
        inner = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (isInnerOpen)
        {
            EditorUi.EndTreeRow();
        }

        EditorUi.EndTreeRow();
        return isInnerOpen ? number : 0;
    }

    private static void BeginFrame()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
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

    private static uint ToPixel(Vector4 color)
    {
        return (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
    }

    private static bool IsColor(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var index = ((int)position.Y * Size) + (int)position.X;
        return (pixels[index] & 0xFFFFFF) == ToPixel(color);
    }

    private static bool HasInk(
        uint[] pixels,
        in UiRectangle row,
        int left,
        int right)
    {
        var background = ToPixel(UiColors.BackgroundPanel);
        for (var y = (int)row.Position.Y; y < (int)(row.Position.Y + row.Size.Y); y++)
        {
            for (var x = left; x < right; x++)
            {
                if ((pixels[(y * Size) + x] & 0xFFFFFF) != background)
                {
                    return true;
                }
            }
        }

        return false;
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
