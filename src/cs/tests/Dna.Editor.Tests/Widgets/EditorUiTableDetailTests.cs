// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTableDetailTests : IDisposable
{
    private const int Size = 256;
    private const float ContentLeft = 22;
    private const float TableTop = 50;
    private const float TableWidth = 212;
    private const float Line = UiSizes.RowHeight;
    private const float DetailLeft = ContentLeft + 1 + 8 + 20;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private readonly bool[] _isOpen = new bool[2];
    private UiRectangle _firstButton;
    private float _secondRowTop;
    private int _pressedButton = -1;

    public EditorUiTableDetailTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void GivenAClosedRow_WhenItIsClickedTwice_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        Show();

        Click(GetFirstRow());
        Assert.Equal([true, false], _isOpen);

        Click(GetFirstRow());
        Assert.Equal([false, false], _isOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAClosedRowWithFocus_WhenEnterAndTheArrowKeysArePressed_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        Show();
        while (Ui.State.FocusedId == 0 || Ui.State.FocusedId != EditorUi.State.Table.RowId)
        {
            Press(Key.Tab);
        }

        Press(Key.Enter);
        Assert.Equal([false, true], _isOpen);
        Press(Key.RightArrow);
        Assert.Equal([false, true], _isOpen);
        Press(Key.LeftArrow);
        Assert.Equal([false, false], _isOpen);
        Press(Key.RightArrow);
        Assert.Equal([false, true], _isOpen);
    }

    [Fact]
    public void GivenATable_WhenARowOpens_ThenItsDetailIsUnderItAndTheNextRowMovesDown()
    {
        InitializeOrSkip();
        Show();
        Assert.Equal(TableTop + 1 + (Line * 2), _secondRowTop);
        var closedCursor = EditorUi.State.WindowLayout.Cursor;

        _isOpen[0] = true;
        Show();

        Assert.Equal(new Vector2(DetailLeft, TableTop + 1 + (Line * 2) + 4), _firstButton.Position);
        var movedBy = 4 + _firstButton.Size.Y + 8;
        Assert.Equal(TableTop + 1 + (Line * 2) + movedBy, _secondRowTop);
        Assert.Equal(closedCursor + new Vector2(0, movedBy), EditorUi.State.WindowLayout.Cursor);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTheSameButtonInTwoDetails_WhenOneIsClicked_ThenOnlyThatOneIsPressed()
    {
        InitializeOrSkip();
        _isOpen[0] = true;
        _isOpen[1] = true;
        Show();

        Click(_firstButton.Position + (_firstButton.Size / 2));

        Assert.Equal(0, _pressedButton);
        Assert.Equal([true, true], _isOpen);
    }

    [Fact]
    public void GivenADetail_WhenATextIsShownInIt_ThenItIsAsWideAsTheTableLeavesRoomFor()
    {
        InitializeOrSkip();
        BeginOpenRow();
        EditorUi.BeginTableDetail();

        EditorUi.TextWrapped("i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i"u8);
        var text = EditorUi.State.WindowLayout.LastItem.Rectangle;
        EditorUi.EndTableDetail();
        EditorUi.EndTable();
        EditorUi.EndWindow();

        Assert.Equal(DetailLeft, text.Position.X);
        Assert.InRange(text.Position.X + text.Size.X, ContentLeft + TableWidth - 1 - 8 - Ui.MeasureText(" i"u8).X, ContentLeft + TableWidth - 1 - 8);
        Assert.True(text.Size.Y > UiTextStyles.LabelLineHeight);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAClosedRow_WhenItsDetailBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginRow(false);

        EditorUi.BeginTableDetail();

        _ = Assert.Single(LogMessages.Messages);
        Assert.False(EditorUi.State.Table.IsInDetail);
    }

    [Fact]
    public void GivenARowWithADetail_WhenASecondDetailBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();
        EditorUi.BeginTableDetail();
        EditorUi.EndTableDetail();

        EditorUi.BeginTableDetail();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADetail_WhenARowAndACellAreShownInIt_ThenEachIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();
        EditorUi.BeginTableDetail();

        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Equal(1, EditorUi.State.Table.RowCount);
    }

    [Fact]
    public void GivenADetailThatWasNotBegun_WhenItIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();

        EditorUi.EndTableDetail();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenADetailThatIsNotEnded_WhenItsWindowIsEnded_ThenItIsAProblemAndTheNextWindowIsAsItWas(bool isTableEnded)
    {
        InitializeOrSkip();
        BeginOpenRow();
        var idCount = Ui.State.Ids.Count;
        EditorUi.BeginTableDetail();
        if (isTableEnded)
        {
            EditorUi.EndTable();
            Assert.Equal(idCount, Ui.State.Ids.Count);
        }

        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(0, Ui.State.Ids.Count);
        Assert.True(EditorUi.BeginWindow("Next"u8, WindowOptions));
        EditorUi.Text("Steps"u8);
        Assert.Equal(ContentLeft, EditorUi.State.WindowLayout.LastItem.Rectangle.Position.X);
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    private static Vector2 GetFirstRow()
    {
        return new Vector2(ContentLeft + 100, TableTop + 1 + (Line * 1.5f));
    }

    private static void BeginOpenRow()
    {
        BeginRow(true);
    }

    private static void BeginRow(bool isOpen)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow("0"u8, ref isOpen);
        EditorUi.TableCell("Frame"u8);
    }

    private void Show()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        ShowRow("0"u8, 0);
        ShowRow("1"u8, 1);
        _secondRowTop = EditorUi.State.Table.TopLeft.Y + EditorUi.State.Table.RowTop;
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private void ShowRow(ReadOnlySpan<byte> label, int index)
    {
        EditorUi.TableRow(label, ref _isOpen[index]);
        EditorUi.TableCell("Frame"u8);
        if (!_isOpen[index])
        {
            return;
        }

        EditorUi.BeginTableDetail();
        if (EditorUi.Button("Copy"u8))
        {
            _pressedButton = index;
        }

        if (index == 0)
        {
            _firstButton = EditorUi.State.WindowLayout.LastItem.Rectangle;
        }

        EditorUi.EndTableDetail();
    }

    private void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Show();
        Send(InputEventType.MouseButtonDown, position);
        Show();
        Send(InputEventType.MouseButtonUp, position);
        Show();
    }

    private void Press(Key key)
    {
        var down = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        var up = new InputEvent
        {
            Type = InputEventType.KeyUp,
            Key = key
        };
        _ = Ui.HandleEvent(down);
        Show();
        _ = Ui.HandleEvent(up);
        Show();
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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
