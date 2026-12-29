// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiWindowFooterTests : IDisposable
{
    private const int Size = 256;
    private const float Padding = 12;
    private const float LineHeight = 1;
    private const float FooterHeight = LineHeight + (Padding * 2) + UiSizes.RowHeight;
    private const float WindowHeight = 200;
    private const float BodyHeight = WindowHeight - UiSizes.HeaderHeight - FooterHeight;

    private static readonly EditorUiWindowOptions WindowOptions = new()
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

    public EditorUiWindowFooterTests()
    {
        LogMessages.Capture();
    }

    private static ref EditorUiWindow Window => ref EditorUi.State.Windows[EditorUi.FixedWindowCount];

    private static float HiddenHeight => Window.ContentSize.Y - (BodyHeight - (Padding * 2));

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenMoreLinesThanFit_WhenAWindowHasAFooter_ThenTheFooterStaysAtItsBottom()
    {
        InitializeOrSkip();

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
        InitializeOrSkip();

        Show(3, default);
        Show(3, default);

        var linesHeight = (UiTextStyles.LabelLineHeight * 3) + (UiSizes.Space1 * 2);
        Assert.Equal(UiSizes.HeaderHeight + linesHeight + (Padding * 2) + FooterHeight, Window.Size.Y);
        Assert.False(Window.IsScrolling);
    }

    [Fact]
    public void GivenAFooterInTheFrameBefore_WhenThereIsNone_ThenItsRoomIsGivenBack()
    {
        InitializeOrSkip();
        Show(1, WindowOptions);

        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.EndWindow();

        Assert.Equal(0, Window.FooterHeight);
    }

    [Fact]
    public void GivenAWindowFollowingItsEnd_WhenLinesAreAdded_ThenTheLastIsInSight()
    {
        InitializeOrSkip();
        Show(20, WindowOptions);
        Show(20, WindowOptions);

        Show(30, WindowOptions);
        Show(30, WindowOptions);

        Assert.Equal(HiddenHeight, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsNotFollowingItsEnd_WhenItIsShown_ThenItStartsAtItsTop()
    {
        InitializeOrSkip();
        var options = WindowOptions with { IsFollowingEnd = false };

        ShowTwice(20, options);

        Assert.Equal(0, Window.Scroll);
    }

    [Fact]
    public void GivenAWindowThatIsScrolledUp_WhenLinesAreAdded_ThenItStaysWhereItIs()
    {
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
        var options = WindowOptions with { Size = new Vector2(236, height) };

        ShowTwice(20, options);

        Assert.InRange(_button.Position.Y, 10 + UiSizes.HeaderHeight + Padding, float.MaxValue);
        Assert.False(Window.IsScrolling);
    }

    [Fact]
    public void GivenAWindowFollowingItsEnd_WhenALineAboveTakesFocus_ThenItStaysInSight()
    {
        InitializeOrSkip();
        _hasButtons = true;
        ShowTwice(20, WindowOptions);

        Focus(0, WindowOptions);
        ShowTwice(20, WindowOptions);

        Assert.InRange(_lines[0].Position.Y, 10 + UiSizes.HeaderHeight, 10 + UiSizes.HeaderHeight + BodyHeight);
    }

    [Fact]
    public void GivenAWindowWithAFooter_WhenALineUnderItTakesFocus_ThenItIsScrolledAboveTheFooter()
    {
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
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
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.WindowFooter();
        Assert.Empty(LogMessages.Messages);
        EditorUi.WindowFooter();
        EditorUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindowThatIsNotFollowingItsEnd_WhenItIsScrolledToItsEnd_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions with { IsFollowingEnd = false }));

        EditorUi.ScrollToEnd();
        EditorUi.EndWindow();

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

    private void Focus(int line, in EditorUiWindowOptions options)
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

    private void ShowTwice(int lineCount, in EditorUiWindowOptions options)
    {
        Show(lineCount, options);
        Show(lineCount, options);
    }

    private void Show(int lineCount, in EditorUiWindowOptions options)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, options));
        if (_isScrolledToEnd)
        {
            EditorUi.ScrollToEnd();
        }

        for (var i = 0; i < lineCount; i++)
        {
            if (_hasButtons)
            {
                Ui.PushId(i);
                _ = EditorUi.Button("Line"u8);
                Ui.PopId();
            }
            else
            {
                EditorUi.Text("Line"u8);
            }

            _lines[i] = EditorUi.State.WindowLayout.LastItem.Rectangle;
        }

        EditorUi.WindowFooter();
        if (_hasSeparator)
        {
            EditorUi.Separator();
        }

        _ = EditorUi.Button("Send"u8);
        _button = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndWindow();
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
