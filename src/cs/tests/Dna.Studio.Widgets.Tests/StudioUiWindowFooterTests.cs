// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiWindowFooterTests : IDisposable
{
    private const int Size = 256;
    private const float Padding = 12;
    private const float LineHeight = 1;
    private const float FooterHeight = LineHeight + (Padding * 2) + UiSizes.RowHeight;
    private const float WindowHeight = 200;
    private const float BodyHeight = WindowHeight - UiSizes.HeaderHeight - FooterHeight;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, WindowHeight),
        IsFollowingEnd = true
    };

    private UiRectangle _button;
    private readonly UiRectangle[] _lines = new UiRectangle[40];
    private bool _isScrolledToEnd;
    private bool _hasButtons;
    private bool _hasSeparator;

    public StudioUiWindowFooterTests()
    {
        LogMessages.Capture();
    }

    private static ref StudioUiWindow Window => ref StudioUi.State.Windows[StudioUi.FixedWindowCount];

    private static float HiddenHeight => Window.ContentSize.Y - (BodyHeight - (Padding * 2));

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenMoreLinesThanFit_WhenAWindowHasAFooter_ThenTheFooterStaysAtItsBottom()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        Show(20, WindowOptions);
        Show(20, WindowOptions);

        Assert.Equal(FooterHeight, Window.FooterHeight);
        Assert.Equal(new Vector2(10 + Padding, 10 + WindowHeight - Padding - UiSizes.RowHeight), _button.Position);
        Assert.True(Window.IsScrolling);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatFitsItsContent_WhenItHasAFooter_ThenItHasRoomForBoth()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);

        Show(3, default);
        Show(3, default);

        var linesHeight = (UiTextStyles.LabelLineHeight * 3) + (UiSizes.Space1 * 2);
        Assert.Equal(UiSizes.HeaderHeight + linesHeight + (Padding * 2) + FooterHeight, Window.Size.Y);
        Assert.False(Window.IsScrolling);
    }

    [Fact]
    public void GivenAFooterInTheFrameBefore_WhenThereIsNone_ThenItsRoomIsGivenBack()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show(1, WindowOptions);

        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        StudioUi.EndWindow();

        Assert.Equal(0, Window.FooterHeight);
    }

    [Fact]
    public void GivenAWindowFollowingItsEnd_WhenLinesAreAdded_ThenTheLastIsInSight()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        Show(20, WindowOptions);
        Show(20, WindowOptions);

        Show(30, WindowOptions);
        Show(30, WindowOptions);

        Assert.Equal(HiddenHeight, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsNotFollowingItsEnd_WhenItIsShown_ThenItStartsAtItsTop()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var options = WindowOptions with { IsFollowingEnd = false };

        ShowTwice(20, options);

        Assert.Equal(0, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsScrolledUp_WhenLinesAreAdded_ThenItStaysWhereItIs()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowTwice(20, WindowOptions);
        Scroll(1);
        Show(20, WindowOptions);
        var scroll = Window.Scroll;

        ShowTwice(30, WindowOptions);

        Assert.InRange(scroll, 1, HiddenHeight - 1);
        Assert.Equal(scroll, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsScrolledUp_WhenItIsScrolledBackDown_ThenItFollowsItsEndAgain()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowTwice(20, WindowOptions);
        Scroll(1);
        Show(20, WindowOptions);
        Scroll(-20);
        Show(20, WindowOptions);

        ShowTwice(30, WindowOptions);

        Assert.Equal(HiddenHeight, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsScrolledUp_WhenItIsScrolledToItsEnd_ThenTheLastLineIsInSight()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowTwice(20, WindowOptions);
        Scroll(1);
        Show(20, WindowOptions);

        _isScrolledToEnd = true;
        Show(20, WindowOptions);
        _isScrolledToEnd = false;
        Show(20, WindowOptions);

        Assert.Equal(HiddenHeight, Window.Scroll);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFittedWindowThatScrolls_WhenItsFooterFillsItsRow_ThenItKeepsItsWidth()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasSeparator = true;
        ShowTwice(40, default);
        Show(40, default);
        var width = Window.Size.X;

        ShowTwice(40, default);

        Assert.True(Window.IsScrolling);
        Assert.Equal(width, Window.Size.X);
    }

    [Theory]
    [InlineData(UiSizes.HeaderHeight + 20)]
    [InlineData(UiSizes.HeaderHeight + FooterHeight + 10)]
    public void GivenAWindowTooLowForItsLines_WhenItHasAFooter_ThenTheFooterIsUnderTheTitleWithoutAScrollbar(float height)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var options = WindowOptions with { Size = new Vector2(236, height) };

        ShowTwice(20, options);

        Assert.InRange(_button.Position.Y, 10 + UiSizes.HeaderHeight + Padding, float.MaxValue);
        Assert.False(Window.IsScrolling);
    }

    [Fact]
    public void GivenAWindowFollowingItsEnd_WhenALineAboveTakesFocus_ThenItStaysInSight()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasButtons = true;
        ShowTwice(20, WindowOptions);

        Focus(0, WindowOptions);
        ShowTwice(20, WindowOptions);

        Assert.InRange(_lines[0].Position.Y, 10 + UiSizes.HeaderHeight, 10 + UiSizes.HeaderHeight + BodyHeight);
    }

    [Fact]
    public void GivenAWindowWithAFooter_WhenALineUnderItTakesFocus_ThenItIsScrolledAboveTheFooter()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        _hasButtons = true;
        var options = WindowOptions with { IsFollowingEnd = false };
        ShowTwice(20, options);

        Focus(5, options);
        ShowTwice(20, options);

        var line = _lines[5];
        Assert.InRange(line.Position.Y + line.Size.Y, 10 + UiSizes.HeaderHeight, 10 + UiSizes.HeaderHeight + BodyHeight);
        Assert.InRange(Window.Scroll, 1, HiddenHeight);
    }

    [Fact]
    public void GivenAWindowAtItsTop_WhenAWidgetInItsFooterTakesFocus_ThenItStaysAtItsTop()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var options = WindowOptions with { IsFollowingEnd = false };
        ShowTwice(20, options);

        Focus(0, options);
        ShowTwice(20, options);

        Assert.True(Window.IsScrolling);
        Assert.Equal(0, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsScrolledUp_WhenItsLinesAreReplacedByMore_ThenItFollowsItsEndAgain()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        ShowTwice(20, WindowOptions);
        Scroll(1);
        Show(20, WindowOptions);
        ShowTwice(1, WindowOptions);

        ShowTwice(30, WindowOptions);

        Assert.Equal(HiddenHeight, Window.Scroll);
    }

    [Fact]
    public void WhenAWindowHasTwoFooters_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));

        StudioUi.WindowFooter();
        Assert.Empty(LogMessages.Messages);
        StudioUi.WindowFooter();
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatIsNotFollowingItsEnd_WhenItIsScrolledToItsEnd_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions with { IsFollowingEnd = false }));

        StudioUi.ScrollToEnd();
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    private static void Scroll(float notches)
    {
        var position = new Vector2(100, 100);
        var mouse = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        var wheel = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MousePosition = position,
            MouseWheel = new Vector2(0, notches)
        };
        _ = Ui.HandleEvent(mouse);
        _ = Ui.HandleEvent(wheel);
    }

    private void Focus(int line, in StudioUiWindowOptions options)
    {
        var tab = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Tab
        };
        var tabCount = line + 2;
        for (var i = 0; i < tabCount; i++)
        {
            Assert.True(Ui.HandleEvent(tab));
            Show(20, options);
        }
    }

    private void ShowTwice(int lineCount, in StudioUiWindowOptions options)
    {
        Show(lineCount, options);
        Show(lineCount, options);
    }

    private void Show(int lineCount, in StudioUiWindowOptions options)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, options));
        if (_isScrolledToEnd)
        {
            StudioUi.ScrollToEnd();
        }

        for (var i = 0; i < lineCount; i++)
        {
            if (_hasButtons)
            {
                Ui.PushId(i);
                _ = StudioUi.Button("Line"u8);
                Ui.PopId();
            }
            else
            {
                StudioUi.Text("Line"u8);
            }

            _lines[i] = StudioUi.State.WindowLayout.LastItem.Rectangle;
        }

        StudioUi.WindowFooter();
        if (_hasSeparator)
        {
            StudioUi.Separator();
        }

        _ = StudioUi.Button("Send"u8);
        _button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndWindow();
    }
}
