// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const int FramesBeforeARepeat = 26;

    [Theory]
    [InlineData(GamepadButton.LeftStick, GamepadButton.RightStick)]
    [InlineData(GamepadButton.RightStick, GamepadButton.LeftStick)]
    public void WhenBothSticksArePressed_ThenTheMenuOpensAndTheSecondPressIsTaken(GamepadButton first, GamepadButton second)
    {
        InitializeOrSkip();
        ShowAgain();

        var isFirstTaken = SendButton(InputEventType.GamepadButtonDown, first);
        var isSecondTaken = SendButton(InputEventType.GamepadButtonDown, second);

        Assert.False(isFirstTaken);
        Assert.True(isSecondTaken);
        Assert.True(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAStickThatWasLetGo_WhenTheOtherIsPressed_ThenTheMenuStaysClosed()
    {
        InitializeOrSkip();
        ShowAgain();
        _ = PressButton(GamepadButton.LeftStick);

        var isTaken = PressButton(GamepadButton.RightStick);

        Assert.False(isTaken);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAPressedStick_WhenTheOtherIsPressedOnAnotherGamepad_ThenTheMenuStaysClosed()
    {
        InitializeOrSkip();
        ShowAgain();
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.LeftStick);

        var isTaken = SendButton(InputEventType.GamepadButtonDown, GamepadButton.RightStick, 2);

        Assert.False(isTaken);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnOpenMenuOrView_WhenBothSticksArePressed_ThenItCloses(bool isView)
    {
        InitializeOrSkip();
        PressBothSticks();
        if (isView)
        {
            _ = PressButton(GamepadButton.South);
            _ = PressButton(GamepadButton.South);
        }

        PressBothSticks();
        RunFrame();
        RunFrame();

        AssertOnlyTheBarIsShown();
        Assert.Equal(DevUiView.None, DevUi.State.View);
    }

    [Fact]
    public void GivenAStickPressedWhileTheDevUiIsNotDrawn_WhenTheOtherIsPressed_ThenTheMenuStaysClosed()
    {
        InitializeOrSkip();
        ShowAgain();
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.LeftStick);
        UiTestFrame.Begin(Width, Height, 1);
        _ = DevUi.TakeEvents([]);
        ShowAgain();

        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.RightStick);

        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenTheProfilePage_WhenARowIsChosenWithAGamepad_ThenItsViewOpens(int row)
    {
        InitializeOrSkip();
        PressBothSticks();
        _ = PressButton(GamepadButton.South);
        for (var i = 0; i < row; i++)
        {
            _ = PressButton(GamepadButton.DownArrow);
        }

        _ = PressButton(GamepadButton.South);

        DevUiView[] views = [DevUiView.TimeHistory, DevUiView.MemoryBudgets, DevUiView.MemoryHistory];
        Assert.Equal(views[row], DevUi.State.View);
    }

    [Fact]
    public void GivenTheProfilePage_WhenEastIsPressed_ThenTheFirstPageIsShown()
    {
        InitializeOrSkip();
        PressBothSticks();
        _ = PressButton(GamepadButton.South);

        _ = PressButton(GamepadButton.East);

        Assert.True(DevUi.State.Menu.IsShown);
        Assert.False(DevUi.State.Menu.IsProfileShown);
    }

    [Fact]
    public void GivenAView_WhenEastIsPressed_ThenTheMenuIsShownOnItsRow()
    {
        InitializeOrSkip();
        ShowMemoryHistory();

        var isTaken = PressButton(GamepadButton.East);

        Assert.True(isTaken);
        AssertProfilePageIsOn(2);
    }

    [Fact]
    public void GivenADirectionHeldInAView_WhenEastIsPressed_ThenTheMenusRowStays()
    {
        InitializeOrSkip();
        ShowMemoryBudgets();
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.DownArrow);

        _ = PressButton(GamepadButton.East);
        ShowFramesAgain(FramesBeforeARepeat);

        AssertProfilePageIsOn(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnOpenMenuOrView_WhenMenuIsPressed_ThenTheGameIsPaused(bool isView)
    {
        InitializeOrSkip();
        PressBothSticks();
        if (isView)
        {
            _ = PressButton(GamepadButton.South);
            _ = PressButton(GamepadButton.South);
        }

        var isTaken = PressButton(GamepadButton.Menu);
        RunFrameWithClock();

        Assert.True(isTaken);
        Assert.True(_clock.IsPaused);
    }

    [Fact]
    public void GivenATimeHistory_WhenTheShoulderButtonsArePressed_ThenThePreviousAndTheNextFrameAreShown()
    {
        InitializeOrSkip();
        ShowFrames(10, 11, 12, 13);
        var newest = Profiler.NewestFrameNumber;
        DevUi.State.TimeHistory.FrameNumber = newest;

        _ = PressButton(GamepadButton.LeftShoulder);
        _ = PressButton(GamepadButton.LeftShoulder);
        var previous = DevUi.State.TimeHistory.FrameNumber;
        _ = PressButton(GamepadButton.RightShoulder);

        Assert.Equal(newest - 2, previous);
        Assert.Equal(newest - 1, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void GivenATimeHistory_WhenWestAndNorthArePressed_ThenItZoomsAndShowsTheSlowestFrame()
    {
        InitializeOrSkip();
        ShowFrames(10, 30, 12, 13);

        _ = PressButton(GamepadButton.West);
        _ = PressButton(GamepadButton.North);

        Assert.Equal(DevUiTimeHistoryZoom.Targets, DevUi.State.TimeHistory.Zoom);
        Assert.Equal(Profiler.FindSlowestFrame(), DevUi.State.TimeHistory.FrameNumber);
        Assert.True(DevUi.State.TimeHistory.IsFrameChosen);
    }

    [Fact]
    public void GivenAMemoryHistory_WhenNorthIsPressedTwice_ThenItStartsOver()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();

        _ = PressButton(GamepadButton.North);
        RunFrame();
        var question = ReadText();
        _ = PressButton(GamepadButton.North);
        RunSecondsWithJobs(3, 64);

        Assert.Contains("PressYagaintoclear", question, StringComparison.Ordinal);
        Assert.Contains("YPressagaintostartover", question, StringComparison.Ordinal);
        Assert.Equal([0, 1, 2], ReadSampleSeconds());
    }

    [Fact]
    public void GivenASnapshotInTheMemoryHistory_WhenLeftShoulderIsPressed_ThenTheCursorIsOnIt()
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = Down(Key.C);
        RunSecondsWithJobs(3, 64);

        _ = PressButton(GamepadButton.LeftShoulder);
        RunFrame();

        Assert.Contains("Snapshot1wastakenat9s.", ReadText(), StringComparison.Ordinal);
        Assert.Contains("D-padMoveintimeLBRBSnapshotViewTakesnapshot", ReadText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(GamepadButton.DownArrow)]
    [InlineData(GamepadButton.LeftTrigger)]
    public void GivenTheQuestionToStartOver_WhenAnotherButtonIsPressed_ThenTheHistoryIsKept(GamepadButton button)
    {
        InitializeOrSkip();
        RunSecondsWithJobs(10, 64);
        ShowMemoryHistory();
        _ = PressButton(GamepadButton.North);

        _ = PressButton(button);

        Assert.False(DevUi.State.MemoryHistory.IsStartOverAsked);
        Assert.True(ReadSampleSeconds().Length >= 10);
    }

    [Fact]
    public void GivenAMemoryHistory_WhenViewIsPressed_ThenASnapshotIsSaved()
    {
        InitializeOrSkip();
        ShowMemoryHistory();

        _ = PressButton(GamepadButton.View);

        _ = Assert.Single(FindSnapshots());
    }

    [Fact]
    public void GivenATimeHistory_WhenAShoulderButtonIsHeld_ThenTheFramesGoOnUntilItIsLetGo()
    {
        InitializeOrSkip();
        ShowFrames(10, 11, 12, 13, 14, 15);
        DevUi.State.TimeHistory.FrameNumber = Profiler.NewestFrameNumber;
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.LeftShoulder);
        var afterPress = DevUi.State.TimeHistory.FrameNumber;

        ShowFramesAgain(FramesBeforeARepeat);
        var whileHeld = DevUi.State.TimeHistory.FrameNumber;
        _ = SendButton(InputEventType.GamepadButtonUp, GamepadButton.LeftShoulder);
        ShowFramesAgain(FramesBeforeARepeat);

        Assert.Equal(afterPress - 1, whileHeld);
        Assert.Equal(whileHeld, DevUi.State.TimeHistory.FrameNumber);
    }

    [Fact]
    public void GivenATimeHistory_WhenWestIsHeld_ThenItZoomsOnce()
    {
        InitializeOrSkip();
        ShowFrames(10, 11);

        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.West);
        ShowFramesAgain(FramesBeforeARepeat);

        Assert.Equal(DevUiTimeHistoryZoom.Targets, DevUi.State.TimeHistory.Zoom);
    }

    [Fact]
    public void GivenAButtonHeldInAView_WhenTheViewCloses_ThenTheGameGetsTheNextButton()
    {
        InitializeOrSkip();
        ShowFrames(10, 11);
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.LeftShoulder);

        _ = Down(Key.Grave);
        ShowFramesAgain(FramesBeforeARepeat);

        Assert.False(PressButton(GamepadButton.South));
    }

    [Theory]
    [InlineData(GamepadStick.Left)]
    [InlineData(GamepadStick.Right)]
    public void GivenAnOpenMenu_WhenAStickIsPushed_ThenFocusMovesAndNotTheGame(GamepadStick stick)
    {
        InitializeOrSkip();
        PressBothSticks();

        var isPushTaken = MoveStick(0, -1, stick);
        var isReturnTaken = MoveStick(0, 0, stick);

        Assert.Equal(1, DevUi.State.Menu.FocusedRow);
        Assert.True(isPushTaken);
        Assert.False(isReturnTaken);
    }

    [Fact]
    public void GivenAPushedStick_WhenTheMenuOpensAndItTurns_ThenFocusStays()
    {
        InitializeOrSkip();
        ShowAgain();
        var isTakenBefore = MoveStick(1, 0);

        PressBothSticks();
        _ = MoveStick(0, -1);

        Assert.False(isTakenBefore);
        Assert.Equal(0, DevUi.State.Menu.FocusedRow);
    }

    [Fact]
    public void GivenAGameScreen_WhenAStickThatClosedTheMenuMovesOn_ThenTheScreenDoesNotUseIt()
    {
        InitializeOrSkip();
        ShowGameScreen();
        DevUi.Show(GameArea);
        PressBothSticks();
        _ = MoveStick(-0.7f, 0);

        var isTaken = MoveStick(-0.9f, 0);
        _ = Ui.HandleEvent(CreateStickMove(-0.9f, 0, GamepadStick.Left));

        Assert.False(isTaken);
        Assert.False(DevUi.State.Menu.IsShown);
        Assert.Equal(Key.None, Ui.State.GamepadKeys.LeftStick.Key);
        Assert.Equal(Key.None, Ui.State.GamepadKeys.RepeatedKey);
    }

    [Fact]
    public void GivenAnArrowHeldInAGameScreen_WhenTheMenuOpens_ThenTheScreenNoLongerRepeatsIt()
    {
        InitializeOrSkip();
        ShowGameScreen();
        DevUi.Show(GameArea);
        _ = Ui.HandleEvent(CreateButton(InputEventType.GamepadButtonDown, GamepadButton.DownArrow, 1));
        var heldBefore = Ui.State.GamepadKeys.RepeatedKey;

        _ = Down(Key.Grave);
        ShowGameScreen();
        DevUi.Show(GameArea);

        Assert.Equal(Key.DownArrow, heldBefore);
        Assert.Equal(Key.None, Ui.State.GamepadKeys.RepeatedKey);
    }

    [Fact]
    public void GivenAClosedMenu_WhenAGamepadIsUsed_ThenItIsTheGames()
    {
        InitializeOrSkip();
        ShowAgain();

        Assert.False(PressButton(GamepadButton.South));
        Assert.False(PressButton(GamepadButton.Menu));
        Assert.False(MoveStick(1, 0));
        RunFrame();
        AssertOnlyTheBarIsShown();
    }

    [Fact]
    public void GivenAnOpenMenu_WhenTheDeviceChanges_ThenTheHintsAreForIt()
    {
        InitializeOrSkip();
        PressBothSticks();
        RunFrame();
        var onGamepad = ReadText();

        _ = Down(Key.DownArrow);
        RunFrame();

        Assert.Contains("D-padMove←→ChangeASelectBClose", onGamepad, StringComparison.Ordinal);
        Assert.Contains("MenuPause", onGamepad, StringComparison.Ordinal);
        Assert.Contains("↑↓Move←→ChangeEnterSelectEscClose", ReadText(), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAView_WhenAGamepadIsUsed_ThenItsHintsAreForIt()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();

        _ = PressButton(GamepadButton.RightTrigger);
        RunFrame();

        var text = ReadText();
        Assert.Contains("D-padMoveLBRBFrameXZoom:WholeframeYSlowestframeMenuPauseBBackL3+R3Close", text, StringComparison.Ordinal);
        Assert.Contains("MovewiththeD-padtochooseone.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAClosedMenu_WhenAGamepadIsUsed_ThenTheBarNamesBothSticks()
    {
        InitializeOrSkip();
        ShowAgain();

        _ = PressButton(GamepadButton.South);
        RunFrame();

        Assert.EndsWith("L3+R3", ReadText(), StringComparison.Ordinal);
    }

    private static void ShowFramesAgain(int count)
    {
        for (var i = 0; i < count; i++)
        {
            ShowAgain();
        }
    }

    private static void PressBothSticks()
    {
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.LeftStick);
        _ = SendButton(InputEventType.GamepadButtonDown, GamepadButton.RightStick);
        _ = SendButton(InputEventType.GamepadButtonUp, GamepadButton.LeftStick);
        _ = SendButton(InputEventType.GamepadButtonUp, GamepadButton.RightStick);
    }

    private static bool PressButton(GamepadButton button)
    {
        var isTaken = SendButton(InputEventType.GamepadButtonDown, button);
        Assert.False(SendButton(InputEventType.GamepadButtonUp, button));
        return isTaken;
    }

    private static bool SendButton(
        InputEventType type,
        GamepadButton button,
        int gamepad = 1)
    {
        return DevUi.HandleEvent(CreateButton(type, button, gamepad));
    }

    private static InputEvent CreateButton(
        InputEventType type,
        GamepadButton button,
        int gamepad)
    {
        return new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            GamepadButton = button
        };
    }

    private static bool MoveStick(
        float x,
        float y,
        GamepadStick stick = GamepadStick.Left)
    {
        return DevUi.HandleEvent(CreateStickMove(x, y, stick));
    }

    private static InputEvent CreateStickMove(
        float x,
        float y,
        GamepadStick stick)
    {
        return new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = 1,
            GamepadStick = stick,
            StickPosition = new Vector2(x, y)
        };
    }
}
