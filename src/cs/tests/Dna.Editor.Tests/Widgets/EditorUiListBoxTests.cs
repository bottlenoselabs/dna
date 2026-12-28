// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiListBoxTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const int FirstWindowIndex = EditorUi.FixedWindowCount;
    private const int RowCount = 12;
    private const int ShownRowCount = 4;
    private const int DisabledRow = 2;
    private const float Inset = UiSizes.Space1 + UiSizes.BorderWidth;

    private static readonly EditorUiListBoxOptions ListOptions = new() { RowCount = ShownRowCount };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private UiRectangle _before;
    private UiRectangle _rows;
    private UiRectangle _after;
    private float _scroll;
    private int _selected = -1;
    private bool _isInForm;
    private bool _isDisabledRowShown;
    private float _windowHeight = 300;
    private int _rowCount = RowCount;

    public EditorUiListBoxTests()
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
    public void GivenAListBox_WhenARowIsClicked_ThenItIsChosen()
    {
        InitializeOrSkip();
        Show();

        Click(RowMiddle(1));
        Show();
        Show();

        Assert.Equal(1, _selected);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAListBoxIsShown_ThenItsLabelIsAboveItAndItFillsTheRow()
    {
        InitializeOrSkip();
        Show();

        var labelBottom = _before.Position.Y + _before.Size.Y + UiSizes.Space1 + UiTextStyles.LabelLineHeight;
        Assert.Equal(labelBottom + UiSizes.Space1 + Inset, _rows.Position.Y);
        Assert.Equal(_before.Position.X + Inset, _rows.Position.X);
        Assert.Equal(EditorUi.State.WindowLayout.ContentWidth - (Inset * 2), _rows.Size.X);
        Assert.Equal(ShownRowCount * UiSizes.RowHeight, _rows.Size.Y);
        Assert.Equal(_rows.Position.Y + _rows.Size.Y + Inset + UiSizes.Space1, _after.Position.Y);
    }

    [Fact]
    public void GivenFewerRowsThanTheListBoxShows_WhenItIsShownAgain_ThenItIsAsTallAsItsRows()
    {
        InitializeOrSkip();
        _rowCount = 2;
        Show();
        Assert.Equal(ShownRowCount * UiSizes.RowHeight, _rows.Size.Y);

        Show();

        Assert.Equal(_rowCount * UiSizes.RowHeight, _rows.Size.Y);
        Assert.Equal(_rows.Position.Y + _rows.Size.Y + Inset + UiSizes.Space1, _after.Position.Y);
    }

    [Fact]
    public void GivenAnEmptyListBox_WhenItIsShownAgain_ThenItIsOneRowTall()
    {
        InitializeOrSkip();
        _rowCount = 0;
        Show();

        Show();

        Assert.Equal(UiSizes.RowHeight, _rows.Size.Y);
    }

    [Fact]
    public void GivenAForm_WhenAListBoxIsShown_ThenItsLabelIsInTheLabelColumn()
    {
        InitializeOrSkip();
        _isInForm = true;
        Show();

        var layout = EditorUi.State.WindowLayout;
        Assert.Equal(layout.ContentTopLeft.X + layout.FormLabelWidth + UiSizes.LabelGap + Inset, _rows.Position.X);
        Assert.Equal(_before.Position.Y + _before.Size.Y + UiSizes.Space1 + Inset, _rows.Position.Y);
    }

    [Fact]
    public void GivenAFocusedListBox_WhenArrowsHomeAndEndArePressed_ThenTheSelectionMovesAndJumps()
    {
        InitializeOrSkip();
        FocusTheList();

        Press(Key.DownArrow);
        Assert.Equal(0, _selected);
        Press(Key.DownArrow);
        Assert.Equal(1, _selected);
        Press(Key.UpArrow);
        Assert.Equal(0, _selected);
        Press(Key.End);
        Assert.Equal(RowCount - 1, _selected);
        Press(Key.Home);
        Assert.Equal(0, _selected);
    }

    [Fact]
    public void GivenAFocusedListBoxWithNothingSelected_WhenUpIsPressed_ThenTheLastRowIsChosen()
    {
        InitializeOrSkip();
        FocusTheList();

        Press(Key.UpArrow);

        Assert.Equal(RowCount - 1, _selected);
    }

    [Fact]
    public void GivenADisabledRow_WhenItIsClicked_ThenItIsNotChosen()
    {
        InitializeOrSkip();
        _isDisabledRowShown = true;
        Show();

        Click(RowMiddle(DisabledRow));
        Show();
        Show();

        Assert.Equal(-1, _selected);
    }

    [Fact]
    public void GivenADisabledRow_WhenDownIsPressedPastIt_ThenItIsSkipped()
    {
        InitializeOrSkip();
        _isDisabledRowShown = true;
        FocusTheList();

        Press(Key.DownArrow);
        Press(Key.DownArrow);
        Press(Key.DownArrow);

        Assert.Equal(DisabledRow + 1, _selected);
    }

    [Fact]
    public void GivenAFocusedListBox_WhenEndAndHomeArePressed_ThenTheChosenRowIsScrolledIntoView()
    {
        InitializeOrSkip();
        FocusTheList();

        Press(Key.End);
        Show();

        Assert.Equal((RowCount - ShownRowCount) * UiSizes.RowHeight, _scroll);
        Press(Key.Home);
        Show();
        Assert.Equal(0, _scroll);
    }

    [Fact]
    public void GivenAListBoxInALowWindow_WhenTheWheelTurnsOnIt_ThenOnlyTheListScrolls()
    {
        InitializeOrSkip();
        _windowHeight = 160;
        Show();
        Send(InputEventType.MouseMove, RowMiddle(0));
        Show();

        Wheel(RowMiddle(0));
        Show();
        Show();

        Assert.True(_scroll > 0);
        Assert.Equal(0, EditorUi.State.Windows[FirstWindowIndex].Scroll);
    }

    [Fact]
    public void GivenAListBox_WhenTheWheelTurnsPastItsEnd_ThenItStopsAtTheLastRow()
    {
        InitializeOrSkip();
        Show();
        Send(InputEventType.MouseMove, RowMiddle(0));
        Show();

        Wheel(RowMiddle(0), -20);
        Show();

        Assert.Equal((RowCount - ShownRowCount) * UiSizes.RowHeight, _scroll);
    }

    [Fact]
    public void GivenAListBoxInALowWindow_WhenTheWheelTurnsOutsideOfIt_ThenOnlyTheWindowScrolls()
    {
        InitializeOrSkip();
        _windowHeight = 160;
        Show();
        var button = _before.Position + (_before.Size / 2);
        Send(InputEventType.MouseMove, button);
        Show();

        Wheel(button);
        Show();
        Show();

        Assert.Equal(0, _scroll);
        Assert.True(EditorUi.State.Windows[FirstWindowIndex].Scroll > 0);
    }

    [Fact]
    public void GivenASelectedRow_WhenTheListBoxIsDrawn_ThenThatRowIsFilled()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _selected = 1;
        Show();
        Show();

        var pixels = DrawAndRead();

        var selected = RowMiddle(1) with { X = _rows.Position.X + 2 };
        var other = RowMiddle(0) with { X = _rows.Position.X + 2 };
        Assert.Equal(ToPixel(UiColors.ToggleOn), pixels[((int)selected.Y * Size) + (int)selected.X] & 0xFFFFFF);
        Assert.Equal(ToPixel(UiColors.BackgroundViewport), pixels[((int)other.Y * Size) + (int)other.X] & 0xFFFFFF);
    }

    [Fact]
    public void GivenNoOpenListBox_WhenARowIsShown_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));

        Assert.False(EditorUi.ListBoxRow("Row"u8, false));
        EditorUi.EndWindow();

        Assert.Contains("EditorUi.ListBoxRow goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoOpenListBox_WhenAListBoxIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));

        EditorUi.EndListBox();
        EditorUi.EndWindow();

        Assert.Contains("EditorUi.EndListBox was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenListBox_WhenAnotherBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(EditorUi.BeginListBox("Outer"u8));

        Assert.False(EditorUi.BeginListBox("Inner"u8));
        EditorUi.EndListBox();
        EditorUi.EndWindow();

        Assert.Contains("a list box can't be inside a list box", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenListBox_WhenAWidgetIsShownInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(EditorUi.BeginListBox("List"u8));

        _ = EditorUi.Button("Button"u8);
        EditorUi.EndListBox();
        EditorUi.EndWindow();

        Assert.Contains("where only EditorUi.ListBoxRow goes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenListBox_WhenItsWindowIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(EditorUi.BeginListBox("List"u8));

        EditorUi.EndWindow();

        Assert.Contains("EditorUi.BeginListBox needs an EditorUi.EndListBox", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(0u, EditorUi.State.ListBox.Id);
    }

    [Fact]
    public void GivenAnOpenListBox_WhenTheUiStartsAgain_ThenItIsForgotten()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));
        Assert.True(EditorUi.BeginListBox("List"u8));

        EditorUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);

        Show();

        Assert.Empty(LogMessages.Messages);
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

    private static void Wheel(Vector2 position, float notches = -1)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MousePosition = position,
            MouseWheel = new Vector2(0, notches)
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

    private EditorUiWindowOptions WindowOptions()
    {
        return new EditorUiWindowOptions
        {
            Position = new Vector2(10, 10),
            Size = new Vector2(300, _windowHeight)
        };
    }

    private Vector2 RowMiddle(int row)
    {
        var top = _rows.Position.Y + (row * UiSizes.RowHeight) - _scroll;
        return new Vector2(_rows.Position.X + (_rows.Size.X / 2), top + (UiSizes.RowHeight / 2));
    }

    private void FocusTheList()
    {
        Show();
        for (var i = 0; i < 3; i++)
        {
            Assert.True(Down(Key.Tab));
            Show();
        }
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
        Show();
    }

    private void Show()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions()));
        _ = EditorUi.Button("Before"u8);
        _before = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (_isInForm)
        {
            EditorUi.BeginForm();
        }

        if (EditorUi.BeginListBox("Rows"u8, ListOptions))
        {
            _rows = EditorUi.State.ListBox.Rows;
            _scroll = EditorUi.State.ListBox.Scroll;
            for (var i = 0; i < _rowCount; i++)
            {
                var rowOptions = new EditorUiListBoxRowOptions { IsDisabled = _isDisabledRowShown && i == DisabledRow };
                Ui.PushId(i);
                if (EditorUi.ListBoxRow(
                    "Row"u8,
                    i == _selected,
                    rowOptions))
                {
                    _selected = i;
                }

                Ui.PopId();
            }

            EditorUi.EndListBox();
        }

        if (_isInForm)
        {
            EditorUi.EndForm();
        }

        _ = EditorUi.Button("After"u8);
        _after = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndWindow();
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
