// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTableDetailTests : IDisposable
{
    private const int Size = 256;
    private const float ContentLeft = 22;
    private const float TableTop = 50;
    private const float TableWidth = 212;
    private const float Line = UiSizes.RowHeight;
    private const float DetailLeft = ContentLeft + 1 + 8 + 20;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private readonly bool[] _isOpen = new bool[2];
    private UiRectangle _firstButton;
    private float _secondRowTop;
    private int _pressedButton = -1;

    public UiTableDetailTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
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
        while (Ui.State.FocusedId == 0 || Ui.State.FocusedId != Ui.State.Table.RowId)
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
        var closedCursor = Ui.State.WindowLayout.Cursor;

        _isOpen[0] = true;
        Show();

        Assert.Equal(new Vector2(DetailLeft, TableTop + 1 + (Line * 2) + 4), _firstButton.Position);
        var movedBy = 4 + _firstButton.Size.Y + 8;
        Assert.Equal(TableTop + 1 + (Line * 2) + movedBy, _secondRowTop);
        Assert.Equal(closedCursor + new Vector2(0, movedBy), Ui.State.WindowLayout.Cursor);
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
        Ui.BeginTableDetail();

        Ui.TextWrapped("i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i i"u8);
        var text = Ui.State.WindowLayout.LastItem.Rectangle;
        Ui.EndTableDetail();
        Ui.EndTable();
        Ui.EndWindow();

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

        Ui.BeginTableDetail();

        _ = Assert.Single(LogMessages.Messages);
        Assert.False(Ui.State.Table.IsInDetail);
    }

    [Fact]
    public void GivenARowWithADetail_WhenASecondDetailBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();
        Ui.BeginTableDetail();
        Ui.EndTableDetail();

        Ui.BeginTableDetail();

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADetail_WhenARowAndACellAreShownInIt_ThenEachIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();
        Ui.BeginTableDetail();

        Ui.TableRow();
        Ui.TableCell("Frame"u8);

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.Equal(1, Ui.State.Table.RowCount);
    }

    [Fact]
    public void GivenADetailThatWasNotBegun_WhenItIsEnded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginOpenRow();

        Ui.EndTableDetail();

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
        Ui.BeginTableDetail();
        if (isTableEnded)
        {
            Ui.EndTable();
            Assert.Equal(idCount, Ui.State.Ids.Count);
        }

        Ui.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(0, Ui.State.Ids.Count);
        Assert.True(Ui.BeginWindow("Next"u8, WindowOptions));
        Ui.Text("Steps"u8);
        Assert.Equal(ContentLeft, Ui.State.WindowLayout.LastItem.Rectangle.Position.X);
        Ui.EndWindow();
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
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.BeginTable();
        Ui.TableColumn("NAME"u8);
        Ui.TableRow("0"u8, ref isOpen);
        Ui.TableCell("Frame"u8);
    }

    private void Show()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        Ui.BeginTable();
        Ui.TableColumn("NAME"u8);
        ShowRow("0"u8, 0);
        ShowRow("1"u8, 1);
        _secondRowTop = Ui.State.Table.TopLeft.Y + Ui.State.Table.RowTop;
        Ui.EndTable();
        Ui.EndWindow();
    }

    private void ShowRow(ReadOnlySpan<byte> label, int index)
    {
        Ui.TableRow(label, ref _isOpen[index]);
        Ui.TableCell("Frame"u8);
        if (!_isOpen[index])
        {
            return;
        }

        Ui.BeginTableDetail();
        if (Ui.Button("Copy"u8))
        {
            _pressedButton = index;
        }

        if (index == 0)
        {
            _firstButton = Ui.State.WindowLayout.LastItem.Rectangle;
        }

        Ui.EndTableDetail();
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
    }
}
