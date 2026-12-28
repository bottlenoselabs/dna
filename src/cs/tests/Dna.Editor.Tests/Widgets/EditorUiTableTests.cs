// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTableTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int FirstWindowIndex = EditorUi.FixedWindowCount;
    private const float WindowPadding = 12;
    private const float WindowHeaderHeight = 28;
    private const float ContentLeft = 22;
    private const float TableTop = 50;
    private const float TableWidth = 212;
    private const float Border = 1;
    private const float InnerLeft = ContentLeft + Border;
    private const float InnerRight = ContentLeft + TableWidth - Border;
    private const float Padding = 8;
    private const float TextTop = 6;
    private const float NumberWidth = 64;
    private const float MsRight = InnerRight - NumberWidth;
    private const float MsLeft = MsRight - NumberWidth;
    private const float EmptyInTheMsColumn = MsLeft + 15;
    private const float EmptyInTheLastColumn = InnerRight - 5;
    private const float CutColumnWidth = 80;
    private const float CutColumnRoom = CutColumnWidth - (Padding * 2);
    private const float CutColumnMiddle = InnerLeft + (CutColumnWidth / 2);
    private const float NoteColumnMiddle = (InnerLeft + CutColumnWidth + InnerRight) / 2;
    private const float TooltipGap = 6;
    private const float ItemSpacing = 4;
    private const double Rest = 0.5;
    private const double AlmostRest = 0.49;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    private static readonly EditorUiWindowOptions NarrowWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(120, 200)
    };

    private static readonly EditorUiWindowOptions FittedWindowOptions = new() { Position = new Vector2(10, 10) };
    private static readonly TimeSpan OneFrame = EditorUiTestFrame.Time;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;
    private bool _isOn;

    public EditorUiTableTests()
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
    public void WhenATableIsDrawn_ThenItIsItsHeaderItsRowsOfCellsAndAFrameAroundThem()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowTimes();
        ShowTimes();

        var table = DrawAndRead();

        ShowWhatTheTimesDraw();
        ShowWhatTheTimesDraw();
        var expected = DrawAndRead();

        Assert.True(HasText(table, InnerLeft, MsLeft, 0));
        Assert.True(HasText(table, InnerLeft, MsLeft, 3));
        Assert.Equal(expected, table);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenATableIsDrawn_ThenItsHeaderIsRaisedWithAStrongLineUnderIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowTimes();
        ShowTimes();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(0) + 1), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1) - 2), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1) - 1), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(InnerLeft, GetLineTop(1) - 1), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(InnerRight - 1, GetLineTop(1) - 1), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1)), UiColors.BackgroundPanel));
    }

    [Fact]
    public void WhenATableIsDrawn_ThenItsFrameIsADividerAroundItsHeaderAndItsRows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var inTheSecondRow = GetLineMiddle(2);
        var bottom = GetLineTop(4);
        ShowTimes();
        ShowTimes();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(ContentLeft - 1, inTheSecondRow), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(ContentLeft, inTheSecondRow), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(InnerLeft, inTheSecondRow), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(InnerRight - 1, inTheSecondRow), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(InnerRight, inTheSecondRow), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(InnerRight + 1, inTheSecondRow), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, TableTop - 1), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, TableTop), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, bottom - 1), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, bottom), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, bottom + 1), UiColors.BackgroundPanel));
    }

    [Theory]
    [InlineData(3, 1, false)]
    [InlineData(3, 2, true)]
    [InlineData(3, 3, false)]
    [InlineData(3, 4, true)]
    [InlineData(2, 2, false)]
    [InlineData(2, 4, false)]
    public void WhenATableIsDrawn_ThenEverySecondRowIsShadedIfItHasThreeColumnsOrMore(
        int columnCount,
        int row,
        bool isShaded)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowLetters(columnCount);
        ShowLetters(columnCount);

        var pixels = DrawAndRead();

        var color = isShaded ? UiColors.BackgroundRaised : UiColors.BackgroundPanel;
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(row)), color));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenARowUnderTheMouse_WhenItsTableIsDrawn_ThenItIsLitAndNoOther(int row)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowLetters(3);
        Move(new Vector2(MsLeft, GetLineMiddle(row)));
        ShowLetters(3);
        ShowLetters(3);

        var pixels = DrawAndRead();

        var first = row == 1 ? UiColors.Divider : UiColors.BackgroundPanel;
        var second = row == 2 ? UiColors.Divider : UiColors.BackgroundRaised;
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(1)), first));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(2)), second));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(3)), UiColors.BackgroundPanel));
    }

    [Theory]
    [InlineData(InnerLeft, 75, 1)]
    [InlineData(InnerRight - 1, 98, 1)]
    [InlineData(MsLeft, 99, 2)]
    [InlineData(InnerLeft - 1, 87, 0)]
    [InlineData(InnerRight, 87, 0)]
    [InlineData(MsLeft, 74, 0)]
    [InlineData(MsLeft, 60, 0)]
    public void GivenTheMouseNearARowsEdge_WhenItsTableIsDrawn_ThenItIsLitFromItsFirstPixelToItsLastAndTheHeaderIsNot(
        float x,
        float y,
        int litRow)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowLetters(3);
        Move(new Vector2(x, y));
        ShowLetters(3);
        ShowLetters(3);

        var pixels = DrawAndRead();

        Assert.Equal(litRow == 1, IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(1)), UiColors.Divider));
        Assert.Equal(litRow == 2, IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(2)), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheLastColumn, GetLineMiddle(0)), UiColors.BackgroundRaised));
    }

    [Fact]
    public void GivenColumnsWithoutAWidth_WhenTheirTableIsDrawn_ThenTheyShareTheRestAndTheFirstTakesTheOddPixel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowShares();
        ShowShares();

        var table = DrawAndRead();

        ShowWhatTheSharesDraw();
        ShowWhatTheSharesDraw();
        var expected = DrawAndRead();

        Assert.True(HasText(table, InnerLeft + 75 + 61, InnerRight, 1));
        Assert.Equal(expected, table);
    }

    [Fact]
    public void GivenAColumnNarrowerThanItsLabel_WhenItsTableIsDrawn_ThenItIsAsWideAsItsLabel()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowAColumnThatIsTooNarrowForItsLabel();
        ShowAColumnThatIsTooNarrowForItsLabel();

        var table = DrawAndRead();

        ShowWhatAColumnAsWideAsItsLabelDraws();
        ShowWhatAColumnAsWideAsItsLabelDraws();
        var expected = DrawAndRead();

        Assert.True(HasText(table, InnerLeft, InnerRight, 0));
        Assert.Equal(expected, table);
    }

    [Fact]
    public void GivenATableWhoseColumnsAllHaveAWidth_WhenItIsDrawn_ThenItIsAsWideAsThey()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var right = InnerLeft + 60 + 70;
        ShowTwoColumnsWithAWidth();
        ShowTwoColumnsWithAWidth();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(right - 1, GetLineTop(0) + 1), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(right, GetLineMiddle(1)), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(right + 1, GetLineMiddle(1)), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(right + 1, GetLineTop(0) + 1), UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAWindowThatIsTooNarrow_WhenATableIsShown_ThenItIsAsWideAsItsColumnsNeed()
    {
        InitializeOrSkip();
        var labelWidth = Ui.MeasureText("NAME"u8, UiTextStyle.PanelTitle).X;

        for (var frame = 0; frame < 2; frame++)
        {
            EditorUiTestFrame.Begin(Size, Size, 1);
            Assert.True(EditorUi.BeginWindow("Test"u8, NarrowWindowOptions));
            EditorUi.BeginTable();
            EditorUi.TableColumn("NAME"u8);
            EditorUi.TableColumnNumber("MS"u8, 100);
            EditorUi.EndTable();
            EditorUi.EndWindow();
        }

        Assert.Equal((Border * 2) + 100 + labelWidth + (Padding * 2), EditorUi.State.Table.Width);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFittedWindow_WhenATableIsShown_ThenTheWindowHasRoomForItsWidestTextAndStaysThatWide()
    {
        InitializeOrSkip();
        var widestText = Ui.MeasureText("Air, climate and plants"u8).X;
        var tableWidth = (Border * 2) + NumberWidth + widestText + (Padding * 2);
        var tableHeight = (Border * 2) + (UiSizes.RowHeight * 3);

        for (var frame = 0; frame < 3; frame++)
        {
            ShowNamesInAFittedWindow();
        }

        Assert.Equal((WindowPadding * 2) + tableWidth, EditorUi.State.Windows[FirstWindowIndex].Size.X);
        Assert.Equal(WindowHeaderHeight + (WindowPadding * 2) + tableHeight, EditorUi.State.Windows[FirstWindowIndex].Size.Y);
        Assert.Equal(tableWidth, EditorUi.State.Table.Width);
        for (var frame = 0; frame < 5; frame++)
        {
            ShowNamesInAFittedWindow();
        }

        Assert.Equal((WindowPadding * 2) + tableWidth, EditorUi.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAFittedWindow_WhenColumnsWithoutAWidthAreShown_ThenAllAreAsWideAsTheWidestTextOfThem()
    {
        InitializeOrSkip();
        var widestText = Ui.MeasureText("Air, climate and plants"u8).X;
        var tableWidth = (Border * 2) + (2 * (widestText + (Padding * 2)));

        for (var frame = 0; frame < 3; frame++)
        {
            EditorUiTestFrame.Begin(Size, Size, 1);
            Assert.True(EditorUi.BeginWindow("Test"u8, FittedWindowOptions));
            EditorUi.BeginTable();
            EditorUi.TableColumn("KIND"u8);
            EditorUi.TableColumn("NAME"u8);
            EditorUi.TableRow();
            EditorUi.TableCell("Step"u8);
            EditorUi.TableCell("Air, climate and plants"u8);
            EditorUi.EndTable();
            EditorUi.EndWindow();
        }

        Assert.True(widestText > Ui.MeasureText("KIND"u8, UiTextStyle.PanelTitle).X);
        Assert.Equal((WindowPadding * 2) + tableWidth, EditorUi.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAFittedWindow_WhenATextIsCutInAColumnWithAWidth_ThenItDoesNotWidenTheWindow()
    {
        InitializeOrSkip();
        var labelWidth = Ui.MeasureText("NOTE"u8, UiTextStyle.PanelTitle).X;
        var tableWidth = (Border * 2) + CutColumnWidth + labelWidth + (Padding * 2);

        for (var frame = 0; frame < 3; frame++)
        {
            EditorUiTestFrame.Begin(Size, Size, 1);
            Assert.True(EditorUi.BeginWindow("Test"u8, FittedWindowOptions));
            EditorUi.BeginTable();
            EditorUi.TableColumn("NAME"u8, CutColumnWidth);
            EditorUi.TableColumn("NOTE"u8);
            EditorUi.TableRow();
            EditorUi.TableCell("A much longer name"u8);
            EditorUi.TableCell("a"u8);
            EditorUi.EndTable();
            EditorUi.EndWindow();
        }

        Assert.True(Ui.MeasureText("A much longer name"u8).X > labelWidth);
        Assert.Equal((WindowPadding * 2) + tableWidth, EditorUi.State.Windows[FirstWindowIndex].Size.X);
    }

    [Fact]
    public void GivenAnIndentedTable_WhenItIsDrawn_ThenItStartsAtTheIndentAndEndsAtTheWindowsRight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var left = ContentLeft + 16;
        ShowAnIndentedTable();
        ShowAnIndentedTable();

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(left - 1, GetLineMiddle(1)), UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, new Vector2(left, GetLineMiddle(1)), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(left + 1, GetLineTop(0) + 1), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(InnerRight, GetLineMiddle(1)), UiColors.Divider));
    }

    [Fact]
    public void GivenATableThatEnded_WhenASecondOneIsShown_ThenItHasItsOwnColumns()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("A"u8);
        EditorUi.TableColumn("B"u8);
        EditorUi.TableColumn("C"u8);
        EditorUi.EndTable();

        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.EndTable();

        Assert.Equal(new Vector2(ContentLeft, TableTop + (Border * 2) + UiSizes.RowHeight + ItemSpacing), EditorUi.State.Table.TopLeft);
        Assert.Equal(1, EditorUi.State.TableColumns.Count);
        EditorUi.EndWindow();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenACellFormatsItsValue_ThenItLooksLikeTheSameTextWritten()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowAFormattedNumber();
        ShowAFormattedNumber();

        var formatted = DrawAndRead();

        ShowAWrittenNumber();
        ShowAWrittenNumber();
        var written = DrawAndRead();

        Assert.True(HasText(formatted, InnerLeft, InnerLeft + NumberWidth, 1));
        Assert.Equal(written, formatted);
    }

    [Fact]
    public void GivenACellWithNoText_WhenItsTableIsDrawn_ThenTheCellIsEmpty()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowACellWithNoText();
        ShowACellWithNoText();

        var pixels = DrawAndRead();

        Assert.True(HasText(pixels, InnerLeft, MsLeft, 1));
        Assert.False(HasText(pixels, MsLeft, MsRight, 1));
        Assert.True(HasText(pixels, MsRight, InnerRight, 1));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATextWiderThanItsCell_WhenItsTableIsDrawn_ThenItEndsWithAnEllipsisAfterTheLettersThatFit()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var text = "Größe über alles hinaus"u8;
        var startLength = CountBytesBeforeAnEllipsis(text, UiTextStyle.Label, CutColumnRoom);
        ShowACutText(text, OneFrame);
        ShowACutText(text, OneFrame);

        var table = DrawAndRead();

        ShowWhatACutTextDraws(text[..startLength]);
        ShowWhatACutTextDraws(text[..startLength]);
        var expected = DrawAndRead();

        Assert.InRange(startLength, 6, text.Length - 6);
        Assert.True(HasText(table, InnerLeft, InnerLeft + CutColumnWidth, 1));
        Assert.Equal(expected, table);
    }

    [Fact]
    public void GivenANumberWiderThanItsCell_WhenItsTableIsDrawn_ThenItStartsAtItsLeftAndEndsWithAnEllipsis()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var number = "1.2.3.4.5.6.7.8.9"u8;
        var startLength = CountBytesBeforeAnEllipsis(number, UiTextStyle.Value, CutColumnRoom);
        ShowACutNumber(number);
        ShowACutNumber(number);

        var table = DrawAndRead();

        ShowWhatACutNumberDraws(number[..startLength]);
        ShowWhatACutNumberDraws(number[..startLength]);
        var expected = DrawAndRead();

        Assert.InRange(startLength, 3, number.Length - 3);
        Assert.NotEqual(startLength, CountBytesBeforeAnEllipsis(number, UiTextStyle.Label, CutColumnRoom));
        Assert.True(HasText(table, InnerLeft, InnerLeft + CutColumnWidth, 1));
        Assert.Equal(expected, table);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(0.5f, false)]
    public void GivenATextAboutAsWideAsItsCellsRoom_WhenItsTableIsDrawn_ThenItIsWholeOnlyIfItFits(float narrowerBy, bool isWhole)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var width = Ui.MeasureText("Game time"u8).X + (Padding * 2) - narrowerBy;
        ShowATextInAColumn(width);
        ShowATextInAColumn(width);

        var table = DrawAndRead();

        ShowWhatAWholeTextInAColumnDraws(width);
        ShowWhatAWholeTextInAColumnDraws(width);
        var whole = DrawAndRead();

        Assert.Equal(isWhole, whole.AsSpan().SequenceEqual(table));
    }

    [Theory]
    [InlineData(AlmostRest, false)]
    [InlineData(Rest, true)]
    public void GivenACutCell_WhenTheMouseRestsOnIt_ThenItsTooltipShowsAfterHalfASecond(double seconds, bool isShown)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOnACutTextsRow(CutColumnMiddle, seconds);

        Assert.Equal(isShown, IsTooltipAt(DrawAndRead(), CutColumnMiddle, GetLineTop(2) + TooltipGap));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACutCell_WhenTheMouseRestsOnAWholeCellInItsRow_ThenNeitherHasATooltip()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();

        RestOnACutTextsRow(NoteColumnMiddle, Rest);

        var pixels = DrawAndRead();

        Assert.False(IsTooltipAt(pixels, CutColumnMiddle, GetLineTop(2) + TooltipGap));
        Assert.False(IsTooltipAt(pixels, NoteColumnMiddle, GetLineTop(2) + TooltipGap));
    }

    [Theory]
    [InlineData(1, 104, true)]
    [InlineData(1, 103, false)]
    [InlineData(0, 80, true)]
    [InlineData(0, 79, false)]
    public void GivenAButtonAfterATable_WhenAPointNearItsTopIsClicked_ThenItStartsUnderTheTablesFrame(
        int rowCount,
        float y,
        bool isOnTheButton)
    {
        InitializeOrSkip();
        _ = ShowAButtonAfterATable(rowCount);
        _ = ShowAButtonAfterATable(rowCount);

        Click(new Vector2(ContentLeft + 4, y));

        Assert.Equal(isOnTheButton, ShowAButtonAfterATable(rowCount));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableWithoutRows_WhenItIsDrawn_ThenItIsItsHeaderInItsFrame()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowAButtonAfterATable(0);
        _ = ShowAButtonAfterATable(0);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(0) + 1), UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1) - 1), UiColors.BorderStrong));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1)), UiColors.Divider));
        Assert.True(IsColor(pixels, new Vector2(EmptyInTheMsColumn, GetLineTop(1) + 1), UiColors.BackgroundPanel));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenATableLongerThanItsWindow_WhenARowOutOfSightIsAdded_ThenItCountsOnlyForAFittedWindowsWidth(bool isFitted)
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, isFitted ? FittedWindowOptions : WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NOTE"u8);
        for (var i = 0; i < 100; i++)
        {
            EditorUi.TableRow();
            EditorUi.TableCell("Short"u8);
        }

        var quadCount = Ui.State.Quads.Count;
        var width = EditorUi.State.Table.WidestTextOfSharedColumns;

        EditorUi.TableRow();
        EditorUi.TableCell("A longer text than every other row has"u8, UiIcon.Error);

        Assert.Equal(quadCount, Ui.State.Quads.Count);
        Assert.Equal(isFitted, EditorUi.State.Table.WidestTextOfSharedColumns > width);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableLongerThanItsWindow_WhenItsRowsAreShown_ThenOnlyThoseAtLeastPartlyInSightAreDrawn()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        ref readonly var clip = ref Ui.State.Clips[^1];
        var bottom = clip.Position.Y + clip.Size.Y;
        var drawnBelow = 0;
        EditorUi.BeginTable();
        EditorUi.TableColumn("NOTE"u8);
        for (var i = 0; i < 20; i++)
        {
            EditorUi.TableRow();
            var quadCount = Ui.State.Quads.Count;
            EditorUi.TableCell("Short"u8);
            var textTop = GetLineTop(i + 1) + TextTop;
            Assert.Equal(textTop + 4 < bottom, Ui.State.Quads.Count > quadCount);
            drawnBelow += Ui.State.Quads.Count > quadCount ? 0 : 1;
        }

        Assert.InRange(drawnBelow, 1, 19);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenAClip_WhenARowIsCutOffAtItsTop_ThenItIsDrawnAndTheRowAboveItIsNot()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var clip = new UiRectangle
        {
            Position = new Vector2(ContentLeft, GetLineTop(2) + 2),
            Size = new Vector2(TableWidth, 60)
        };
        EditorUi.BeginTable();
        EditorUi.TableColumn("NOTE"u8);
        Ui.PushClip(clip);
        EditorUi.TableRow();
        var quadCount = Ui.State.Quads.Count;
        EditorUi.TableCell("Above"u8);
        Assert.Equal(quadCount, Ui.State.Quads.Count);

        EditorUi.TableRow();
        quadCount = Ui.State.Quads.Count;
        EditorUi.TableCell("Cut off"u8);
        Assert.True(Ui.State.Quads.Count > quadCount);
        Ui.PopClip();
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    [Theory]
    [InlineData(UiIcon.Error)]
    [InlineData(UiIcon.Warning)]
    [InlineData(UiIcon.Info)]
    public void WhenACellHasAnIcon_ThenTheIconIsBeforeItsTextInItsColor(UiIcon icon)
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("LEVEL"u8);
        EditorUi.TableRow();
        var firstQuad = Ui.State.Quads.Count;

        EditorUi.TableCell("Word"u8, icon);

        ref readonly var mark = ref Ui.State.Quads[firstQuad];
        ref readonly var letter = ref Ui.State.Quads[firstQuad + 1];
        var color = icon == UiIcon.Error ? UiColors.Error : icon == UiIcon.Warning ? UiColors.Warning : UiColors.TextMuted;
        Assert.Equal(color, mark.Color);
        Assert.Equal(UiColors.Text, letter.Color);
        Assert.InRange(mark.TopLeft.X, InnerLeft, InnerLeft + Padding);
        Assert.InRange(letter.ShapeTopLeft.X, InnerLeft + Padding + 16, InnerLeft + Padding + 24);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenATableBeginsOutsideAWindow_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        EditorUi.BeginTable();

        _ = Assert.Single(LogMessages.Messages);
        Assert.False(EditorUi.State.Table.IsOpen);
    }

    [Fact]
    public void GivenAnOpenDropdown_WhenATableBeginsInItsList_ThenItIsAProblem()
    {
        InitializeOrSkip();
        ShowADropdown();
        ShowADropdown();
        Click(new Vector2(ContentLeft + 4, GetLineMiddle(0)));
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        Assert.True(EditorUi.BeginDropdown("Count"u8, "One"u8));

        EditorUi.BeginTable();

        _ = Assert.Single(LogMessages.Messages);
        Assert.False(EditorUi.State.Table.IsOpen);
        EditorUi.EndDropdown();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAForm_WhenATableBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginForm();

        EditorUi.BeginTable();

        _ = Assert.Single(LogMessages.Messages);
        Assert.False(EditorUi.State.Table.IsOpen);
        EditorUi.EndForm();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenTable_WhenAnotherBeginsInIt_ThenItIsAProblemAndTheFirstGoesOn()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);

        EditorUi.BeginTable();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenSameLineAfterAWidget_WhenATableBegins_ThenItIsAProblemAndTheTableStartsARowOfItsOwn()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.SameLine();

        EditorUi.BeginTable();

        _ = Assert.Single(LogMessages.Messages);
        var top = TableTop + UiSizes.RowHeight + ItemSpacing;
        var heightOfAHeader = (Border * 2) + UiSizes.RowHeight;
        Assert.Equal(new Vector2(ContentLeft, top), EditorUi.State.Table.TopLeft);
        EditorUi.TableColumn("NAME"u8);
        EditorUi.EndTable();
        Assert.Equal(new Vector2(ContentLeft, top + heightOfAHeader + ItemSpacing), EditorUi.State.WindowLayout.Cursor);
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenAColumnIsAddedOutsideATable_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.TableColumn("NAME"u8);

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.TableColumn("NAME"u8, NumberWidth);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        Assert.Equal(3, LogMessages.Messages.Count);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenATableWithARow_WhenAColumnIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow();

        EditorUi.TableColumn("MS"u8);

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(1, EditorUi.State.TableColumns.Count);
        EditorUi.TableCell("Frame"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableThatEnded_WhenARowIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.EndTable();

        EditorUi.TableRow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(1, EditorUi.State.Table.RowCount);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenATableWithoutAColumn_WhenARowIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();

        EditorUi.TableRow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(0, EditorUi.State.Table.RowCount);
    }

    [Fact]
    public void GivenATableWithoutAColumn_WhenItEnds_ThenItIsAProblemAndItTakesNoRoom()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();

        EditorUi.EndTable();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(new Vector2(ContentLeft, TableTop), EditorUi.State.WindowLayout.Cursor);
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableWithoutARow_WhenACellIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);

        EditorUi.TableCell("Frame"u8);

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableThatEnded_WhenACellIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.EndTable();

        EditorUi.TableCell("Steps"u8);

        Assert.Contains("EditorUi.TableCell goes after an EditorUi.TableRow", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenARowWithACellTooFew_WhenTheNextRowStarts_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        Assert.Empty(LogMessages.Messages);

        EditorUi.TableRow();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.TableCell("Steps"u8);
        EditorUi.TableCell("0.09"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenALastRowWithACellTooFew_WhenTheTableEnds_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        Assert.Empty(LogMessages.Messages);

        EditorUi.EndTable();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenARowWithAllOfItsCells_WhenACellIsAdded_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.TableCell("1.62"u8);
        Assert.Empty(LogMessages.Messages);

        EditorUi.TableCell("1.00"u8);

        Assert.Contains("EditorUi.TableCell was called more times", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableThatEnded_WhenItEndsAgain_ThenItIsAProblemAndItTakesNoMoreRoom()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.EndTable();
        var cursor = EditorUi.State.WindowLayout.Cursor;

        EditorUi.EndTable();

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(cursor, EditorUi.State.WindowLayout.Cursor);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenAnOpenTable_WhenItsWindowEnds_ThenItIsAProblemAndTheNextWindowIsNotInATable()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);

        EditorUi.EndWindow();

        _ = Assert.Single(LogMessages.Messages);
        Assert.True(EditorUi.BeginWindow("Next"u8, WindowOptions));
        EditorUi.Text("Steps"u8);
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenTable_WhenAWidgetIsAdded_ThenItIsAProblemAndItIsNotShown()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);

        EditorUi.Text("Steps"u8);

        _ = Assert.Single(LogMessages.Messages);
        Assert.Equal(new Vector2(ContentLeft, TableTop), EditorUi.State.WindowLayout.Cursor);
        EditorUi.EndTable();
        EditorUi.EndWindow();
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableThatFillsItsRow_WhenSameLineIsCalled_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8, NumberWidth);
        EditorUi.EndTable();

        EditorUi.SameLine();

        _ = Assert.Single(LogMessages.Messages);
        EditorUi.EndWindow();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenACellOrATable_WhenATooltipIsAddedAfterIt_ThenItIsAProblem(bool isAfterTheTable)
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _ = EditorUi.Checkbox("Clouds"u8, ref _isOn);
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        if (isAfterTheTable)
        {
            EditorUi.EndTable();
        }

        EditorUi.Tooltip("The whole frame"u8);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableWithSixteenColumns_WhenOneMoreIsAdded_ThenItIsAProblemAndItIsLeftOut()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        for (var column = 0; column < 16; column++)
        {
            EditorUi.TableColumn("ABCDEFGHIJKLMNOP"u8);
        }

        Assert.Empty(LogMessages.Messages);
        Assert.Equal(16, EditorUi.State.TableColumns.Count);

        EditorUi.TableColumn(""u8);

        Assert.Contains("A table can have 16 columns", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(16, EditorUi.State.TableColumns.Count);
    }

    [Fact]
    public void WhenATablesLabelsAreOneByteOver256Together_ThenItIsAProblemAndTheLastIsLeftOut()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();
        for (var column = 0; column < 15; column++)
        {
            EditorUi.TableColumn("ABCDEFGHIJKLMNOP"u8);
        }

        EditorUi.TableColumn("ABCDEFGHIJKLMNOPQ"u8);

        Assert.Contains("labels of 256 bytes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(15, EditorUi.State.TableColumns.Count);
    }

    [Fact]
    public void GivenAnOpenTable_WhenTheUiStartsAgain_ThenItIsNotInTheTableOfTheUiBefore()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        EditorUi.BeginTable();

        EditorUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.Text("Steps"u8);

        EditorUi.EndWindow();
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATableThatWasShown_WhenItIsShownAgain_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        ShowEverythingInATable();
        Move(new Vector2(CutColumnMiddle, GetLineMiddle(1)));
        ShowEverythingInATable();
        ShowEverythingInATable();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowEverythingInATable();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.Empty(LogMessages.Messages);
    }

    private static float GetLineTop(int line)
    {
        return TableTop + Border + (line * UiSizes.RowHeight);
    }

    private static float GetLineMiddle(int line)
    {
        return GetLineTop(line) + (UiSizes.RowHeight / 2);
    }

    private static int CountBytesBeforeAnEllipsis(
        ReadOnlySpan<byte> text,
        UiTextStyle style,
        float room)
    {
        var ellipsisWidth = Ui.MeasureText("…"u8, style).X;
        var startLength = 0;
        for (var length = 1; length < text.Length; length++)
        {
            var isWhole = (text[length] & 0xC0) != 0x80;
            if (isWhole && Ui.MeasureText(text[..length], style).X + ellipsisWidth <= room)
            {
                startLength = length;
            }
        }

        return startLength;
    }

    private static void Move(Vector2 position)
    {
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        _ = Ui.HandleEvent(move);
    }

    private static void Click(Vector2 position)
    {
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        var release = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        Move(position);
        _ = Ui.HandleEvent(press);
        _ = Ui.HandleEvent(release);
    }

    private static void BeginWindow(TimeSpan elapsedTime)
    {
        Ui.BeginFrame(
            Size,
            Size,
            1,
            elapsedTime);
        EditorUi.BeginFrame();
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
    }

    private static void ShowTimes()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableColumnNumber("TIMES"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.TableCell("1.62"u8);
        EditorUi.TableCell("1.00"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Steps"u8);
        EditorUi.TableCell("0.09"u8);
        EditorUi.TableCell("12.00"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Ui"u8);
        EditorUi.TableCell("0.50"u8);
        EditorUi.TableCell("1.00"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatTheTimesDraw()
    {
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddLabel(InnerLeft, "NAME"u8);
        AddNumberLabel(MsRight, "MS"u8);
        AddNumberLabel(InnerRight, "TIMES"u8);
        AddText(InnerLeft, 1, "Frame"u8);
        AddNumber(MsRight, 1, "1.62"u8);
        AddNumber(InnerRight, 1, "1.00"u8);
        AddShade(2);
        AddText(InnerLeft, 2, "Steps"u8);
        AddNumber(MsRight, 2, "0.09"u8);
        AddNumber(InnerRight, 2, "12.00"u8);
        AddText(InnerLeft, 3, "Ui"u8);
        AddNumber(MsRight, 3, "0.50"u8);
        AddNumber(InnerRight, 3, "1.00"u8);
        AddFrame(ContentLeft, TableWidth, 3);
        EditorUi.EndWindow();
    }

    private static void ShowLetters(int columnCount)
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        for (var column = 0; column < columnCount; column++)
        {
            EditorUi.TableColumn("A"u8);
        }

        for (var row = 0; row < 4; row++)
        {
            EditorUi.TableRow();
            for (var column = 0; column < columnCount; column++)
            {
                EditorUi.TableCell("a"u8);
            }
        }

        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowShares()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("A"u8);
        EditorUi.TableColumn("B"u8, 61);
        EditorUi.TableColumnNumber("C"u8, 0);
        EditorUi.TableRow();
        EditorUi.TableCell("a"u8);
        EditorUi.TableCell("b"u8);
        EditorUi.TableCell("7"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatTheSharesDraw()
    {
        var secondLeft = InnerLeft + 75;
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddLabel(InnerLeft, "A"u8);
        AddLabel(secondLeft, "B"u8);
        AddNumberLabel(InnerRight, "C"u8);
        AddText(InnerLeft, 1, "a"u8);
        AddText(secondLeft, 1, "b"u8);
        AddNumber(InnerRight, 1, "7"u8);
        AddFrame(ContentLeft, TableWidth, 1);
        EditorUi.EndWindow();
    }

    private static void ShowAColumnThatIsTooNarrowForItsLabel()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("SLOWEST"u8, 10);
        EditorUi.TableColumn("B"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("a"u8);
        EditorUi.TableCell("b"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatAColumnAsWideAsItsLabelDraws()
    {
        var secondLeft = InnerLeft + Ui.MeasureText("SLOWEST"u8, UiTextStyle.PanelTitle).X + (Padding * 2);
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddLabel(InnerLeft, "SLOWEST"u8);
        AddLabel(secondLeft, "B"u8);
        AddText(InnerLeft, 1, "a"u8);
        AddText(secondLeft, 1, "b"u8);
        AddFrame(ContentLeft, TableWidth, 1);
        EditorUi.EndWindow();
    }

    private static void ShowTwoColumnsWithAWidth()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("A"u8, 60);
        EditorUi.TableColumn("B"u8, 70);
        EditorUi.TableRow();
        EditorUi.TableCell("a"u8);
        EditorUi.TableCell("b"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowNamesInAFittedWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, FittedWindowOptions));
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Air, climate and plants"u8);
        EditorUi.TableCell("0.08"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Ui"u8);
        EditorUi.TableCell("0.50"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowAnIndentedTable()
    {
        BeginWindow(OneFrame);
        EditorUi.Indent();
        EditorUi.BeginTable();
        EditorUi.TableColumn("A"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("a"u8);
        EditorUi.EndTable();
        EditorUi.Unindent();
        EditorUi.EndWindow();
    }

    private static void ShowAFormattedNumber()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("{0:F2}"u8, 1.5f);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowAWrittenNumber()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("1.50"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowACellWithNoText()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8);
        EditorUi.TableColumnNumber("GOAL"u8, NumberWidth);
        EditorUi.TableColumnNumber("TIMES"u8, NumberWidth);
        EditorUi.TableRow();
        EditorUi.TableCell("Frame"u8);
        EditorUi.TableCell(default);
        EditorUi.TableCell("1.00"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowACutText(ReadOnlySpan<byte> text, TimeSpan elapsedTime)
    {
        BeginWindow(elapsedTime);
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8, CutColumnWidth);
        EditorUi.TableColumn("NOTE"u8);
        EditorUi.TableRow();
        EditorUi.TableCell(text);
        EditorUi.TableCell("Short"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatACutTextDraws(ReadOnlySpan<byte> start)
    {
        var secondLeft = InnerLeft + CutColumnWidth;
        var ellipsisLeft = InnerLeft + Padding + Ui.MeasureText(start).X;
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddLabel(InnerLeft, "NAME"u8);
        AddLabel(secondLeft, "NOTE"u8);
        AddText(InnerLeft, 1, start);
        Ui.AddText(new Vector2(ellipsisLeft, GetLineTop(1) + TextTop), "…"u8, UiColors.Text);
        AddText(secondLeft, 1, "Short"u8);
        AddFrame(ContentLeft, TableWidth, 1);
        EditorUi.EndWindow();
    }

    private static void ShowACutNumber(ReadOnlySpan<byte> number)
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumnNumber("MS"u8, CutColumnWidth);
        EditorUi.TableColumn("NOTE"u8);
        EditorUi.TableRow();
        EditorUi.TableCell(number);
        EditorUi.TableCell("Short"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatACutNumberDraws(ReadOnlySpan<byte> start)
    {
        var secondLeft = InnerLeft + CutColumnWidth;
        var startPosition = new Vector2(InnerLeft + Padding, GetLineTop(1) + TextTop);
        var ellipsisPosition = startPosition + new Vector2(Ui.MeasureText(start, UiTextStyle.Value).X, 0);
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddNumberLabel(secondLeft, "MS"u8);
        AddLabel(secondLeft, "NOTE"u8);
        Ui.AddText(
            startPosition,
            start,
            UiTextStyle.Value,
            UiColors.Text);
        Ui.AddText(
            ellipsisPosition,
            "…"u8,
            UiTextStyle.Value,
            UiColors.Text);
        AddText(secondLeft, 1, "Short"u8);
        AddFrame(ContentLeft, TableWidth, 1);
        EditorUi.EndWindow();
    }

    private static void ShowATextInAColumn(float width)
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("N"u8, width);
        EditorUi.TableColumn("NOTE"u8);
        EditorUi.TableRow();
        EditorUi.TableCell("Game time"u8);
        EditorUi.TableCell("Short"u8);
        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void ShowWhatAWholeTextInAColumnDraws(float width)
    {
        var secondLeft = InnerLeft + width;
        BeginWindow(OneFrame);
        AddHeader(ContentLeft, TableWidth);
        AddLabel(InnerLeft, "N"u8);
        AddLabel(secondLeft, "NOTE"u8);
        AddText(InnerLeft, 1, "Game time"u8);
        AddText(secondLeft, 1, "Short"u8);
        AddFrame(ContentLeft, TableWidth, 1);
        EditorUi.EndWindow();
    }

    private static void RestOnACutTextsRow(float x, double seconds)
    {
        var text = "A much longer name"u8;
        ShowACutText(text, OneFrame);
        ShowACutText(text, OneFrame);
        Move(new Vector2(x, GetLineMiddle(1)));
        ShowACutText(text, OneFrame);
        ShowACutText(text, TimeSpan.FromSeconds(seconds));
    }

    private static void ShowADropdown()
    {
        BeginWindow(OneFrame);
        if (EditorUi.BeginDropdown("Count"u8, "One"u8))
        {
            EditorUi.EndDropdown();
        }

        EditorUi.EndWindow();
    }

    private static bool ShowAButtonAfterATable(int rowCount)
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("A"u8);
        for (var row = 0; row < rowCount; row++)
        {
            EditorUi.TableRow();
            EditorUi.TableCell("a"u8);
        }

        EditorUi.EndTable();
        var isClicked = EditorUi.Button("Go"u8);
        EditorUi.EndWindow();
        return isClicked;
    }

    private static void ShowEverythingInATable()
    {
        BeginWindow(OneFrame);
        EditorUi.BeginTable();
        EditorUi.TableColumn("NAME"u8, CutColumnWidth);
        EditorUi.TableColumnNumber("MS"u8, NumberWidth);
        EditorUi.TableColumn("NOTE"u8);
        for (var row = 0; row < 4; row++)
        {
            EditorUi.TableRow();
            EditorUi.TableCell("A much longer name"u8);
            EditorUi.TableCell("{0:F2}"u8, 1.5f);
            EditorUi.TableCell(default);
        }

        EditorUi.EndTable();
        EditorUi.EndWindow();
    }

    private static void AddHeader(float left, float width)
    {
        var header = new UiRectangle
        {
            Position = new Vector2(left + Border, TableTop + Border),
            Size = new Vector2(width - (Border * 2), UiSizes.RowHeight)
        };
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(1) };
        var line = new UiRectangle
        {
            Position = new Vector2(left + Border, TableTop + UiSizes.RowHeight),
            Size = new Vector2(width - (Border * 2), Border)
        };
        Ui.AddRectangle(header, UiColors.BackgroundRaised, options);
        Ui.AddRectangle(line, UiColors.BorderStrong);
    }

    private static void AddShade(int row)
    {
        var shade = new UiRectangle
        {
            Position = new Vector2(InnerLeft, GetLineTop(row)),
            Size = new Vector2(TableWidth - (Border * 2), UiSizes.RowHeight)
        };
        Ui.AddRectangle(shade, UiColors.BackgroundRaised);
    }

    private static void AddFrame(
        float left,
        float width,
        int rowCount)
    {
        var frame = new UiRectangle
        {
            Position = new Vector2(left, TableTop),
            Size = new Vector2(width, (Border * 2) + (UiSizes.RowHeight * (rowCount + 1)))
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(2),
            BorderWidth = Border,
            BorderColor = UiColors.Divider
        };
        Ui.AddRectangle(frame, default, options);
    }

    private static void AddLabel(float columnLeft, ReadOnlySpan<byte> label)
    {
        Ui.AddText(
            new Vector2(columnLeft + Padding, GetLineTop(0) + TextTop),
            label,
            UiTextStyle.PanelTitle,
            UiColors.TextMuted);
    }

    private static void AddNumberLabel(float columnRight, ReadOnlySpan<byte> label)
    {
        var left = columnRight - Padding - Ui.MeasureText(label, UiTextStyle.PanelTitle).X;
        Ui.AddText(
            new Vector2(left, GetLineTop(0) + TextTop),
            label,
            UiTextStyle.PanelTitle,
            UiColors.TextMuted);
    }

    private static void AddText(
        float columnLeft,
        int row,
        ReadOnlySpan<byte> text)
    {
        Ui.AddText(new Vector2(columnLeft + Padding, GetLineTop(row) + TextTop), text, UiColors.Text);
    }

    private static void AddNumber(
        float columnRight,
        int row,
        ReadOnlySpan<byte> number)
    {
        var left = columnRight - Padding - Ui.MeasureText(number, UiTextStyle.Value).X;
        Ui.AddText(
            new Vector2(left, GetLineTop(row) + TextTop),
            number,
            UiTextStyle.Value,
            UiColors.Text);
    }

    private static bool HasText(
        uint[] pixels,
        float left,
        float right,
        int line)
    {
        var brightest = 0u;
        var top = (int)GetLineTop(line) + 4;
        var bottom = (int)GetLineTop(line + 1) - 4;
        for (var y = top; y < bottom; y++)
        {
            for (var x = (int)left; x < (int)right; x++)
            {
                brightest = Math.Max(brightest, pixels[(y * Size) + x] & 0xFF);
            }
        }

        return brightest > 0x80;
    }

    private static bool IsTooltipAt(
        uint[] pixels,
        float x,
        float top)
    {
        return IsColor(pixels, new Vector2(x, top), UiColors.BorderStrong) && IsColor(pixels, new Vector2(x, top + 1), UiColors.BackgroundViewport);
    }

    private static bool IsColor(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var red = (uint)MathF.Round(color.X * 255);
        var green = (uint)MathF.Round(color.Y * 255);
        var blue = (uint)MathF.Round(color.Z * 255);
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        return (pixel & 0xFFFFFF) == (red | (green << 8) | (blue << 16));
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
