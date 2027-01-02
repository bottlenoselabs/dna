// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[CollectionDefinition(nameof(Gpu), DisableParallelization = true)]
[Collection(nameof(Gpu))]
public sealed class GameUiMenuTests : IDisposable
{
    private const int Width = 1920;
    private const int Height = 1080;
    private const int RowLeft = 104;
    private const int FirstRowTop = 142;
    private const int RowHeight = 64;
    private const int PanelPadding = 8;
    private const int PlayRow = 1;
    private const int MusicRow = 2;
    private const int MapRow = 3;
    private const int VolumeRow = 4;
    private const int QuitRow = 5;

    private static readonly Vector2 BackKey = new(470, 1006);
    private static readonly Vector2 Outside = new(1800, 900);
    private static readonly Vector2 CancelButton = new(766, 568);
    private static readonly Vector2 ConfirmButton = new(1154, 568);
    private static readonly Vector2 VolumeRailLeft = new(660, FirstRowTop + (VolumeRow * RowHeight) + (RowHeight / 2));

    private int _width = Width;
    private int _height = Height;
    private int _scale = 1;
    private bool _isShown = true;
    private bool _isOtherScreenShown;
    private bool _isContinueClicked;
    private bool _isPlayClicked;
    private bool _isQuitClicked;
    private bool _isBack;
    private bool _isMusicOn;
    private int _mapChange;
    private float _volume = 50;
    private bool _isDialogOpen;
    private bool _isConfirmed;
    private int _tab;
    private Vector2 _tabCenter;

    public GameUiMenuTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GameUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAGameMenuIsShown_ThenEnterPressesItsFirstRowThatIsNotDisabled()
    {
        InitializeOrSkip();
        Show();

        Press(Key.Enter);

        Assert.True(_isPlayClicked);
        Assert.False(_isContinueClicked);
        Assert.False(_isQuitClicked);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenFocusOnTheFirstRow_WhenUpIsPressed_ThenTheLastRowHasFocus()
    {
        InitializeOrSkip();
        Show();

        Press(Key.UpArrow);

        Assert.Equal(QuitRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenFocusOnTheLastRow_WhenDownIsPressed_ThenItSkipsTheDisabledRow()
    {
        InitializeOrSkip();
        Show();
        Press(Key.UpArrow);

        Press(Key.DownArrow);

        Assert.Equal(PlayRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void WhenTheMouseMovesOverARow_ThenTheRowHasFocus()
    {
        InitializeOrSkip();
        Show();

        MoveMouse(GetRowCenter(QuitRow));
        Show();
        Show();

        Assert.Equal(QuitRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenTheMouseAtRestOnARow_WhenUpIsPressed_ThenFocusLeavesTheRow()
    {
        InitializeOrSkip();
        Show();
        MoveMouse(GetRowCenter(QuitRow));
        Show();
        Show();

        Press(Key.UpArrow);

        Assert.Equal(VolumeRow, GameUi.Screen.FocusedRow);
    }

    [Theory]
    [InlineData(1920, 1080, 1)]
    [InlineData(960, 540, 1)]
    [InlineData(3840, 2160, 2)]
    public void GivenASizeOfTheScreen_WhenARowIsClicked_ThenOnlyThatRowSaysSo(
        int width,
        int height,
        int scale)
    {
        InitializeOrSkip();
        _width = width;
        _height = height;
        _scale = scale;
        Show();

        Click(GetRowCenter(QuitRow));

        Assert.True(_isQuitClicked);
        Assert.False(_isPlayClicked);
        Assert.Equal(new Vector2(width, height) / scale, Ui.Size);
    }

    [Fact]
    public void WhenADisabledRowIsClicked_ThenNothingIsPressed()
    {
        InitializeOrSkip();
        Show();

        Click(GetRowCenter(0));

        Assert.False(_isContinueClicked);
        Assert.Equal(PlayRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenFocusOnAToggle_WhenEnterIsPressed_ThenItIsOn()
    {
        InitializeOrSkip();
        Show();
        FocusRow(MusicRow);

        Press(Key.Enter);

        Assert.True(_isMusicOn);
    }

    [Theory]
    [InlineData(Key.LeftArrow, -1)]
    [InlineData(Key.RightArrow, 1)]
    [InlineData(Key.Enter, 1)]
    public void GivenFocusOnAChoice_WhenAKeyChangesIt_ThenItSaysWhichWay(Key key, int change)
    {
        InitializeOrSkip();
        Show();
        FocusRow(MapRow);

        Press(key);

        Assert.Equal(change, _mapChange);
    }

    [Theory]
    [InlineData(830, -1)]
    [InlineData(1010, 1)]
    public void WhenAChoicesArrowIsClicked_ThenItSaysWhichWay(int x, int change)
    {
        InitializeOrSkip();
        Show();

        Click(GetRowCenter(MapRow) with { X = x });

        Assert.Equal(change, _mapChange);
    }

    [Theory]
    [InlineData(50, Key.RightArrow, 60)]
    [InlineData(50, Key.LeftArrow, 40)]
    [InlineData(100, Key.RightArrow, 100)]
    [InlineData(0, Key.LeftArrow, 0)]
    public void GivenFocusOnASlider_WhenAnArrowIsPressed_ThenItMovesAStepInItsRange(
        float volume,
        Key key,
        float changed)
    {
        InitializeOrSkip();
        _volume = volume;
        Show();
        FocusRow(VolumeRow);

        Press(key);

        Assert.Equal(changed, _volume);
    }

    [Fact]
    public void GivenASliderThatIsHeld_WhenTheMousePassesItsEnd_ThenItIsAtItsMaximum()
    {
        InitializeOrSkip();
        Show();
        MoveMouse(VolumeRailLeft + new Vector2(26, 0));
        _ = Send(InputEventType.MouseButtonDown, VolumeRailLeft + new Vector2(26, 0));
        Show();
        Assert.Equal(10, _volume);

        MoveMouse(Outside);
        Show();

        Assert.Equal(100, _volume);
    }

    [Theory]
    [InlineData(GpuPixelFormat.Rgba8Unorm, 0.6f)]
    [InlineData(GpuPixelFormat.Bgra8Srgb, 0.84f)]
    public void WhenAGameScreenIsShown_ThenItDimsTheGameForHowTheFormatBlends(GpuPixelFormat format, float opacity)
    {
        InitializeOrSkip(format);

        ShowUntilFaded();

        var scrim = Ui.State.Shapes.Items[0];
        Assert.Equal(new Vector2(Width, Height), scrim.BottomRight - scrim.TopLeft);
        Assert.Equal(opacity, scrim.Color.Opacity, 0.002f);
    }

    [Fact]
    public void WhenAGameScreenOpens_ThenTheDimFadesIn()
    {
        InitializeOrSkip();

        Show();
        var first = Dim;
        Show();
        Show();

        Assert.Equal(0, first, 0.001f);
        Assert.InRange(Dim, 0.05f, 0.55f);
    }

    [Fact]
    public void GivenLessMotion_WhenAGameScreenOpens_ThenItIsDimAtOnce()
    {
        InitializeOrSkip();
        GameUi.IsMotionReduced = true;

        Show();

        Assert.Equal(0.6f, Dim, 0.001f);
    }

    [Fact]
    public void GivenAGameScreen_WhenAnotherRowGetsFocus_ThenTheGameStaysAsDim()
    {
        InitializeOrSkip();
        ShowUntilFaded();
        FocusRow(VolumeRow);

        Show();

        Assert.Equal(0.6f, Dim, 0.001f);
    }

    [Theory]
    [InlineData(Key.E, 1)]
    [InlineData(Key.PageDown, 1)]
    [InlineData(Key.Q, 2)]
    [InlineData(Key.PageUp, 2)]
    public void GivenTheFirstTab_WhenAKeyChangesIt_ThenItGoesToTheNextOrTheOneBeforeAndWraps(Key key, int tab)
    {
        InitializeOrSkip();
        ShowTabs();

        Assert.True(Down(key));
        ShowTabs();

        Assert.Equal(tab, _tab);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(Key.E, 0)]
    [InlineData(Key.Q, 1)]
    public void GivenTheLastTab_WhenAKeyChangesIt_ThenItGoesToTheFirstOrTheOneBefore(Key key, int tab)
    {
        InitializeOrSkip();
        _tab = 2;
        ShowTabs();

        Assert.True(Down(key));
        ShowTabs();

        Assert.Equal(tab, _tab);
    }

    [Fact]
    public void GivenTabs_WhenTwoTabsKeysArePressedInOneFrame_ThenTheLastOneCounts()
    {
        InitializeOrSkip();
        ShowTabs();

        Assert.True(Down(Key.E));
        Assert.True(Down(Key.Q));
        ShowTabs();

        Assert.Equal(2, _tab);
    }

    [Fact]
    public void GivenTabs_WhenATabsKeyIsHeld_ThenTheTabChangesOnce()
    {
        InitializeOrSkip();
        ShowTabs();
        Assert.True(Down(Key.E));
        ShowTabs();

        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyRepeat,
            Key = Key.E
        };
        _ = Ui.HandleEvent(inputEvent);
        ShowTabs();

        Assert.Equal(1, _tab);
    }

    [Fact]
    public void GivenAScreenWhoseTabsAreGone_WhenATabsKeyIsPressed_ThenTheTabStays()
    {
        InitializeOrSkip();
        ShowTabs();
        BeginFrame();
        GameUi.BeginScreen("Settings"u8);
        GameUi.EndScreen();

        Assert.True(Down(Key.E));
        ShowTabs();

        Assert.Equal(0, _tab);
    }

    [Fact]
    public void GivenTabsThatWereHidden_WhenATabsKeyIsPressedAsTheyOpen_ThenTheTabStays()
    {
        InitializeOrSkip();
        ShowTabs();
        BeginFrame();
        BeginFrame();

        _ = Down(Key.E);
        ShowTabs();

        Assert.Equal(0, _tab);
    }

    [Fact]
    public void GivenAGameScreenThatClosed_WhenAnArrowIsPressed_ThenItIsForTheWidgetWithFocus()
    {
        InitializeOrSkip();
        Show();
        BeginFrame();
        BeginFrame();
        Ui.State.FocusedId = 1;
        _ = Ui.Focus(1, out _);
        _ = Ui.Focus(2, out _);

        Assert.True(Down(Key.DownArrow));
        BeginFrame();

        Assert.Equal(1u, Ui.State.FocusedId);
        Assert.Equal(new Vector2(0, 1), Ui.State.Keys.Arrows);
    }

    [Fact]
    public void GivenAGameMenu_WhenTheGameUiShutsDown_ThenItsMemoryIsFreed()
    {
        InitializeOrSkip();
        var liveCount = Memory.Allocator.LiveCount;
        Show();
        var shownCount = Memory.Allocator.LiveCount;

        GameUi.Shutdown();

        Assert.Equal(liveCount + 1, shownCount);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public void GivenTabs_WhenATabsKeyAndAnotherArePressedInOneFrame_ThenOnlyTheTabChanges(Key key)
    {
        InitializeOrSkip();
        ShowTabs();

        Assert.True(Down(key));
        Assert.True(Down(Key.E));
        ShowTabs();

        Assert.Equal(1, _tab);
        Assert.False(_isPlayClicked);
        Assert.False(_isBack);
    }

    [Fact]
    public void GivenARowThatTheMouseHolds_WhenAKeyPressesIt_ThenLettingGoDoesNothing()
    {
        InitializeOrSkip();
        Show();
        MoveMouse(GetRowCenter(PlayRow));
        _ = Send(InputEventType.MouseButtonDown, GetRowCenter(PlayRow));
        Show();
        Press(Key.Enter);
        Assert.True(_isPlayClicked);

        _ = Send(InputEventType.MouseButtonUp, GetRowCenter(PlayRow));
        Show();

        Assert.False(_isPlayClicked);
    }

    [Theory]
    [InlineData(Key.LeftArrow, false)]
    [InlineData(Key.RightArrow, true)]
    public void GivenAToggle_WhenAnArrowIsPressedTwice_ThenItStaysAtThatSide(Key key, bool isOn)
    {
        InitializeOrSkip();
        _isMusicOn = !isOn;
        Show();
        FocusRow(MusicRow);

        Press(key);
        Press(key);

        Assert.Equal(isOn, _isMusicOn);
    }

    [Fact]
    public void WhenATabIsClicked_ThenItIsChosen()
    {
        InitializeOrSkip();
        ShowTabs();

        MoveMouse(_tabCenter);
        _ = Send(InputEventType.MouseButtonDown, _tabCenter);
        _ = Send(InputEventType.MouseButtonUp, _tabCenter);
        ShowTabs();

        Assert.Equal(2, _tab);
    }

    [Fact]
    public void GivenARowWithFocusInATab_WhenThePlayerComesBackToTheTab_ThenTheRowHasFocus()
    {
        InitializeOrSkip();
        ShowTabs();
        Assert.True(Down(Key.DownArrow));
        ShowTabs();
        Assert.Equal(1, GameUi.Screen.FocusedRow);
        Assert.True(Down(Key.E));
        ShowTabs();
        Assert.Equal(0, GameUi.Screen.FocusedRow);

        Assert.True(Down(Key.Q));
        ShowTabs();

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void WhenATabIsShownOutsideGameTabs_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();
        GameUi.BeginScreen("Game"u8);

        Assert.False(GameUi.Tab("First"u8, true));

        AssertProblem("GameUi.Tab goes between");
    }

    [Theory]
    [InlineData(1920, 1080, 1)]
    [InlineData(3840, 2160, 2)]
    public void WhenAKeyPromptIsShown_ThenItsPlateIsAroundItsCenter(
        int width,
        int height,
        int scale)
    {
        InitializeOrSkip();
        UiTestFrame.Begin(width, height, scale);

        GameUi.KeyPrompt(Ui.Size / 2, "Esc"u8, "Pause"u8);

        var plate = Ui.State.Shapes.Items[0];
        var center = (plate.TopLeft + plate.BottomRight) / 2;
        Assert.Equal(width / 2f, center.X, 0.01f);
        Assert.Equal(height / 2f, center.Y, 0.01f);
        Assert.Equal(72 * height / 1080f, plate.BottomRight.Y - plate.TopLeft.Y, 0.01f);
        Assert.Equal(new Vector2(width, height) / scale, Ui.Size);
    }

    [Fact]
    public void WhenAKeyPromptIsShownInAGameScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();
        GameUi.BeginScreen("Game"u8);

        GameUi.KeyPrompt(Vector2.Zero, "Esc"u8, "Pause"u8);

        AssertProblem("GameUi.KeyPrompt goes outside");
    }

    [Fact]
    public void WhenASlidersRailIsClickedInOneFrame_ThenItsValueIsWhereTheMouseIs()
    {
        InitializeOrSkip();
        Show();

        Click(VolumeRailLeft + new Vector2(52, 0));

        Assert.Equal(20, _volume);
    }

    [Fact]
    public void WhenTheBackKeyIsClicked_ThenTheMenuGoesBack()
    {
        InitializeOrSkip();
        Show();

        Click(BackKey);

        Assert.True(_isBack);
    }

    [Fact]
    public void GivenAMenuWithoutABackLabel_WhenEscapeIsPressed_ThenItDoesNotGoBack()
    {
        InitializeOrSkip();
        ShowMenuWithoutBack();
        Assert.True(Down(Key.Escape));

        Assert.False(ShowMenuWithoutBack());
    }

    [Fact]
    public void WhenAGameScreenEnds_ThenTheMousePositionIsInTheUisPixels()
    {
        InitializeOrSkip();
        _scale = 2;
        Show();
        MoveMouse(Outside);

        Show();

        Assert.Equal(Outside / 2, Ui.State.MousePosition);
    }

    [Fact]
    public void WhenAMenuEnds_ThenItsPanelIsAroundItsRows()
    {
        InitializeOrSkip();

        Show();

        var panel = Ui.State.Shapes.Items[GameUi.Screen.ListShape];
        Assert.Equal(FirstRowTop - PanelPadding, panel.TopLeft.Y);
        Assert.Equal(FirstRowTop + ((QuitRow + 1) * RowHeight) + PanelPadding, panel.BottomRight.Y);
    }

    [Fact]
    public void WhenAMenuHasMoreRowsThanFit_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();
        GameUi.BeginScreen("Game"u8);
        GameUi.BeginMenu();
        for (var i = 0; i < 8; i++)
        {
            Ui.PushId(i);
            _ = GameUi.MenuButton("Row"u8);
            Ui.PopId();
        }

        Assert.Empty(LogMessages.Messages);
        _ = GameUi.MenuButton("Ninth"u8);

        AssertProblem("can have 8 rows");
    }

    [Fact]
    public void GivenAGameDialogThatIsNew_WhenTheClickThatOpenedItIsOverItsButton_ThenItStaysOpen()
    {
        InitializeOrSkip();
        Show();
        _isDialogOpen = true;

        Click(ConfirmButton);

        Assert.False(_isConfirmed);
        Assert.True(_isDialogOpen);
    }

    [Theory]
    [InlineData(Key.Escape)]
    [InlineData(Key.Backspace)]
    public void WhenABackKeyIsPressed_ThenTheMenuGoesBackOnce(Key key)
    {
        InitializeOrSkip();
        Show();

        Press(key);

        Assert.True(_isBack);
        Show();
        Assert.False(_isBack);
    }

    [Fact]
    public void GivenARowWithFocus_WhenTheScreenIsShownAgainAfterAnother_ThenTheRowHasFocus()
    {
        InitializeOrSkip();
        Show();
        FocusRow(MapRow);
        _isOtherScreenShown = true;
        Show();
        Assert.Equal(0, GameUi.Screen.FocusedRow);

        _isOtherScreenShown = false;
        Show();

        Assert.Equal(MapRow, GameUi.Screen.FocusedRow);
        Press(Key.RightArrow);
        Assert.Equal(1, _mapChange);
    }

    [Fact]
    public void GivenAGameScreen_WhenItIsNoLongerShown_ThenTheGameGetsTheMouseAndTheKeys()
    {
        InitializeOrSkip();
        Show();
        Assert.True(Send(InputEventType.MouseMove, Outside));
        Assert.True(Down(Key.A));

        _isShown = false;
        Show();
        Show();

        Assert.False(Send(InputEventType.MouseMove, Outside));
        Assert.False(Down(Key.A));
        Assert.False(Down(Key.DownArrow));
    }

    [Fact]
    public void WhenFocusMovesToAnotherRow_ThenItsBarFadesInAsTheOtherFadesOut()
    {
        InitializeOrSkip();
        Show();
        Assert.Equal([1f], GetFocusBars());

        Press(Key.DownArrow);
        Show();
        Show();

        var bars = GetFocusBars();
        Assert.Equal(2, bars.Length);
        Assert.Equal(1, bars[0] + bars[1], 0.004f);
        Assert.InRange(bars[1], 0.05f, 0.95f);
        ShowUntilFaded();
        Assert.Equal([1f], GetFocusBars());
    }

    [Fact]
    public void GivenAGameScreen_WhenAnotherFollows_ThenTheGameStaysDim()
    {
        InitializeOrSkip();
        ShowUntilFaded();

        _isOtherScreenShown = true;
        Show();

        Assert.Equal(0.6f, Dim, 0.001f);
    }

    [Fact]
    public void GivenAGameDialogOverTabs_WhenATabsKeyIsPressed_ThenTheTabStays()
    {
        InitializeOrSkip();
        _isDialogOpen = true;
        ShowTabs();
        ShowTabs();

        Assert.True(Down(Key.E));
        ShowTabs();
        ShowTabs();

        Assert.Equal(0, _tab);
        Assert.True(_isDialogOpen);
    }

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    [InlineData(Key.Backspace)]
    public void WhenAGameDialogOpens_ThenAKeyThatIsPressedCancelsIt(Key key)
    {
        InitializeOrSkip();
        OpenDialog();

        Press(key);

        Assert.False(_isDialogOpen);
        Assert.False(_isConfirmed);
        Assert.False(_isBack);
        Assert.False(_isQuitClicked);
    }

    [Theory]
    [InlineData(Key.LeftArrow)]
    [InlineData(Key.RightArrow)]
    [InlineData(Key.Tab)]
    public void GivenAGameDialog_WhenFocusMoves_ThenEnterConfirmsIt(Key key)
    {
        InitializeOrSkip();
        OpenDialog();

        Press(key);
        Press(Key.Enter);

        Assert.True(_isConfirmed);
        Assert.False(_isDialogOpen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAGameDialog_WhenAButtonIsClicked_ThenItCloses(bool isConfirm)
    {
        InitializeOrSkip();
        OpenDialog();

        Click(isConfirm ? ConfirmButton : CancelButton);

        Assert.Equal(isConfirm, _isConfirmed);
        Assert.False(_isDialogOpen);
    }

    [Fact]
    public void WhenAGameDialogOpens_ThenItsCancelButtonIsLitAndTheOtherIsNot()
    {
        InitializeOrSkip();

        OpenDialog();
        ShowUntilFaded();

        var shapes = Ui.State.Shapes.Items.ToArray();
        var cancel = Assert.Single(shapes, static shape => shape.BorderColor == UiColors.Accent && shape.Color == UiColors.BackgroundRaised);
        var confirm = Assert.Single(shapes, static shape => shape.BorderColor == UiColors.Divider && shape.Color == UiColors.BackgroundPanel);
        Assert.True(cancel.Center.X < confirm.Center.X);
    }

    [Fact]
    public void GivenAGameDialog_WhenARowUnderItIsClicked_ThenNothingHappens()
    {
        InitializeOrSkip();
        OpenDialog();

        Click(GetRowCenter(PlayRow));

        Assert.False(_isPlayClicked);
        Assert.True(_isDialogOpen);
        Assert.Equal(QuitRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAGameDialog_WhenItCloses_ThenTheRowBeforeItHasFocus()
    {
        InitializeOrSkip();
        OpenDialog();
        Press(Key.Escape);
        Show();

        Press(Key.Enter);

        Assert.True(_isQuitClicked);
    }

    [Fact]
    public void GivenAGameScreenInAFrame_WhenAnotherBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        Show();

        GameUi.BeginScreen("Second"u8);

        AssertProblem("show one at a time");
    }

    [Fact]
    public void WhenARowIsShownOutsideAGameMenu_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();

        Assert.False(GameUi.MenuButton("Play"u8));

        AssertProblem("rows go between");
    }

    [Fact]
    public void WhenAGameMenuBeginsOutsideAGameScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();

        GameUi.BeginMenu();

        AssertProblem("GameUi.BeginMenu goes between");
    }

    [Fact]
    public void WhenAGameDialogIsShownOutsideAGameScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();
        var isOpen = true;

        Assert.False(GameUi.Dialog(
            "Quit?"u8,
            "It starts over."u8,
            "Quit"u8,
            ref isOpen));

        AssertProblem("GameUi.Dialog goes between");
    }

    [Fact]
    public void WhenAGameScreenEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginFrame();

        GameUi.EndScreen();

        AssertProblem("without a GameUi.BeginScreen");
    }

    private static float Dim => Ui.State.Shapes.Items[0].Color.Opacity;

    private static float[] GetFocusBars()
    {
        var bars = new List<float>();
        foreach (var quad in Ui.State.Shapes.Items)
        {
            if (quad.Color with { A = byte.MaxValue } == UiColors.Accent)
            {
                bars.Add(quad.Color.Opacity);
            }
        }

        return [.. bars];
    }

    private static void AssertProblem(string message)
    {
        Assert.Contains(message, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPressInTheGame_WhenItIsReleasedOverAMenuThatOpened_ThenTheReleaseIsTheGames()
    {
        InitializeOrSkip();
        _isShown = false;
        Show();
        var isPressForUi = Send(InputEventType.MouseButtonDown, GetRowCenter(PlayRow));
        _isShown = true;
        Show();

        var isReleaseForUi = Send(InputEventType.MouseButtonUp, GetRowCenter(PlayRow));

        Show();
        Assert.False(isPressForUi);
        Assert.False(isReleaseForUi);
        Assert.False(_isPlayClicked);
    }

    [Fact]
    public void GivenAPressOnAMenu_WhenItIsReleasedAfterTheMenuClosed_ThenTheReleaseIsNotTheGames()
    {
        InitializeOrSkip();
        Show();
        var isPressForUi = Send(InputEventType.MouseButtonDown, Outside);
        _isShown = false;
        Show();

        var isReleaseForUi = Send(InputEventType.MouseButtonUp, Outside);

        Assert.True(isPressForUi);
        Assert.True(isReleaseForUi);
    }

    private static void InitializeOrSkip(GpuPixelFormat format = GpuPixelFormat.Rgba8Unorm)
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(format).IsError);
    }

    private static Vector2 GetRowCenter(int row)
    {
        return new Vector2(RowLeft + (RowHeight * 2), FirstRowTop + (row * RowHeight) + (RowHeight / 2));
    }

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        return Ui.HandleEvent(inputEvent);
    }

    private bool Send(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position * _height / Height
        };
        return Ui.HandleEvent(inputEvent);
    }

    private void MoveMouse(Vector2 position)
    {
        _ = Send(InputEventType.MouseMove, position);
    }

    private void Click(Vector2 position)
    {
        MoveMouse(position);
        _ = Send(InputEventType.MouseButtonDown, position);
        _ = Send(InputEventType.MouseButtonUp, position);
        Show();
    }

    private void Press(Key key)
    {
        Assert.True(Down(key));
        Show();
    }

    private void FocusRow(int row)
    {
        for (var i = PlayRow; i < row; i++)
        {
            Press(Key.DownArrow);
        }

        Assert.Equal(row, GameUi.Screen.FocusedRow);
    }

    private void OpenDialog()
    {
        Show();
        Press(Key.UpArrow);
        Press(Key.Enter);
        Assert.True(_isDialogOpen);
        Show();
    }

    private void BeginFrame()
    {
        UiTestFrame.Begin(_width, _height, _scale);
    }

    private void Show()
    {
        BeginFrame();
        if (!_isShown)
        {
            return;
        }

        GameUi.BeginScreen(_isOtherScreenShown ? "Other"u8 : "Game"u8);
        GameUi.BeginMenu();
        if (_isOtherScreenShown)
        {
            _ = GameUi.MenuButton("First"u8);
        }
        else
        {
            ShowRows();
        }

        _isBack = GameUi.EndMenu("Back"u8);
        _isDialogOpen |= _isQuitClicked;
        _isConfirmed = GameUi.Dialog(
            "Quit?"u8,
            "It starts over."u8,
            "Quit"u8,
            ref _isDialogOpen);
        GameUi.EndScreen();
    }

    private void ShowUntilFaded()
    {
        for (var i = 0; i < 15; i++)
        {
            Show();
        }
    }

    private void ShowTabs()
    {
        BeginFrame();
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginTabs();
        for (var i = 0; i < 3; i++)
        {
            Ui.PushId(i);
            var tabLeft = GameUi.Screen.TabLeft;
            if (GameUi.Tab("Tab"u8, _tab == i))
            {
                _tab = i;
            }

            _tabCenter = new Vector2(tabLeft + 30, GameUi.Screen.Top + 22);
            Ui.PopId();
        }

        GameUi.EndTabs();
        GameUi.BeginMenu();
        _isPlayClicked = GameUi.MenuButton("First"u8);
        _ = GameUi.MenuButton("Second"u8);
        _isBack = GameUi.EndMenu("Back"u8);
        _ = GameUi.Dialog(
            "Quit?"u8,
            "It starts over."u8,
            "Quit"u8,
            ref _isDialogOpen);
        GameUi.EndScreen();
    }

    private bool ShowMenuWithoutBack()
    {
        BeginFrame();
        GameUi.BeginScreen("Game"u8);
        GameUi.BeginMenu();
        _ = GameUi.MenuButton("Play"u8);
        var isBack = GameUi.EndMenu(default);
        GameUi.EndScreen();
        return isBack;
    }

    private void ShowRows()
    {
        var continueOptions = new GameUiMenuRowOptions { IsDisabled = true };
        _isContinueClicked = GameUi.MenuButton("Continue"u8, continueOptions);
        _isPlayClicked = GameUi.MenuButton("Play"u8);
        _ = GameUi.MenuToggle("Music"u8, ref _isMusicOn);
        _mapChange = GameUi.MenuChoice("Map"u8, "Hills"u8);
        var volumeOptions = new GameUiMenuSliderOptions
        {
            Maximum = 100,
            Step = 10
        };
        _ = GameUi.MenuSlider(
            "Volume"u8,
            ref _volume,
            volumeOptions);
        _isQuitClicked = GameUi.MenuButton("Quit"u8);
    }
}
