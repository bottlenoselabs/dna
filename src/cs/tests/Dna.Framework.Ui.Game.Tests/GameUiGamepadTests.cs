// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GameUiGamepadTests : IDisposable
{
    private const int RowCount = 6;
    private const int VolumeRow = 1;
    private const int ScreenRow = 3;
    private const int ToggleRow = RowCount - 1;
    private const int FramesBeforeRepeat = 23;
    private const int FramesPerRepeat = 6;

    private int _tab;
    private int _pressedRow = -1;
    private int _toggleChangeCount;
    private float _volume = 50;
    private bool _isBack;
    private bool _isOtherScreen;
    private bool _isDialogOpen;
    private bool _isConfirmed;
    private bool _isOn;

    public GameUiGamepadTests()
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
    }

    public void Dispose()
    {
        GameUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
    }

    [Fact]
    public void GivenAMenu_WhenSouthIsPressed_ThenTheFocusedRowIsPressed()
    {
        Show();
        Press(GamepadButton.DownArrow);
        Press(GamepadButton.DownArrow);

        Press(GamepadButton.South);

        Assert.Equal(2, _pressedRow);
    }

    [Theory]
    [InlineData(GamepadButton.RightArrow, 60)]
    [InlineData(GamepadButton.LeftArrow, 40)]
    public void GivenAFocusedSlider_WhenAnArrowIsPressed_ThenItsValueChanges(GamepadButton button, float volume)
    {
        Show();
        Press(GamepadButton.DownArrow);

        Press(button);

        Assert.Equal(volume, _volume);
    }

    [Theory]
    [InlineData(GamepadButton.East)]
    [InlineData(GamepadButton.Menu)]
    public void GivenAMenu_WhenEastOrMenuIsPressed_ThenItGoesBack(GamepadButton button)
    {
        Show();

        Press(button);

        Assert.True(_isBack);
    }

    [Theory]
    [InlineData(GamepadButton.RightShoulder, 1)]
    [InlineData(GamepadButton.LeftShoulder, 2)]
    public void GivenTabs_WhenAShoulderButtonIsPressed_ThenTheTabChanges(GamepadButton button, int tab)
    {
        Show();

        Press(button);

        Assert.Equal(tab, _tab);
    }

    [Fact]
    public void GivenADialog_WhenRightAndSouthArePressed_ThenItIsConfirmed()
    {
        _isDialogOpen = true;
        Show();
        Show();
        Press(GamepadButton.RightArrow);

        Press(GamepadButton.South);

        Assert.True(_isConfirmed);
    }

    [Fact]
    public void GivenAMenu_WhenTheStickIsPushedFurther_ThenFocusMovesOnce()
    {
        Show();

        MoveStick(0, -0.5f);
        MoveStick(0, -0.7f);
        MoveStick(0.1f, -1);
        MoveStick(0, -0.5f);
        MoveStick(0, -0.7f);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAPushedStick_WhenItIsLetGoAndPushedAgain_ThenFocusMovesAgain()
    {
        Show();
        MoveStick(0, -1);

        MoveStick(0, 0);
        MoveStick(0, -1);

        Assert.Equal(2, GameUi.Screen.FocusedRow);
    }

    [Theory]
    [InlineData(1, 0, 60)]
    [InlineData(-0.9f, 0.3f, 40)]
    public void GivenAFocusedSlider_WhenTheStickIsPushedSideways_ThenItsValueChanges(
        float x,
        float y,
        float volume)
    {
        Show();
        Press(GamepadButton.DownArrow);

        MoveStick(x, y);

        Assert.Equal(volume, _volume);
    }

    [Theory]
    [InlineData(FramesBeforeRepeat, 1)]
    [InlineData(FramesBeforeRepeat + 3, 2)]
    [InlineData(FramesBeforeRepeat + 3 + FramesPerRepeat, 3)]
    public void GivenAMenu_WhenDownIsHeld_ThenFocusMovesAgainAfterAWhile(int frameCount, int row)
    {
        Show();

        _ = Send(InputEventType.GamepadButtonDown, GamepadButton.DownArrow);
        ShowFrames(frameCount);

        Assert.Equal(row, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAHeldArrow_WhenItIsLetGo_ThenFocusStays()
    {
        Show();
        _ = Send(InputEventType.GamepadButtonDown, GamepadButton.DownArrow);
        Show();

        _ = Send(InputEventType.GamepadButtonUp, GamepadButton.DownArrow);
        ShowFrames(FramesBeforeRepeat * 2);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAPushedStick_WhenItIsLetGo_ThenFocusStays()
    {
        Show();
        MoveStick(0, -1);

        MoveStick(0, 0);
        ShowFrames(FramesBeforeRepeat * 2);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAFocusedToggle_WhenSouthIsHeld_ThenItChangesOnce()
    {
        Show();
        Press(GamepadButton.UpArrow);

        _ = Send(InputEventType.GamepadButtonDown, GamepadButton.South);
        ShowFrames(FramesBeforeRepeat * 2);

        Assert.Equal(1, _toggleChangeCount);
    }

    [Fact]
    public void GivenAHeldArrow_WhenAMenuOpensAgain_ThenFocusStaysWhereItWas()
    {
        Show();
        _ = Send(InputEventType.GamepadButtonDown, GamepadButton.DownArrow);
        Show();

        for (var i = 0; i < FramesBeforeRepeat * 2; i++)
        {
            UiTestFrame.Begin(1920, 1080, 1);
        }

        ShowFrames(FramesBeforeRepeat * 2);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAHeldArrow_WhenAnotherScreenOpens_ThenFocusStaysOnItsFirstRow()
    {
        Show();
        _ = Send(InputEventType.GamepadButtonDown, GamepadButton.DownArrow);
        Show();

        _isOtherScreen = true;
        ShowFrames(FramesBeforeRepeat * 2);

        Assert.Equal(0, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAPushedStick_WhenAMenuOpens_ThenFocusIsOnItsFirstRow()
    {
        MoveStickOnly(0, -1);

        ShowFrames(FramesBeforeRepeat * 2);
        MoveStick(0, -0.9f);

        Assert.Equal(0, GameUi.Screen.FocusedRow);
    }

    [Theory]
    [InlineData(GamepadStick.Left)]
    [InlineData(GamepadStick.Right)]
    public void GivenAStickPushedBeforeAMenuOpened_WhenItTurns_ThenFocusStays(GamepadStick stick)
    {
        UiTestFrame.Begin(1920, 1080, 1);
        _ = MoveStickOnly(1, 0, stick);
        Show();

        Assert.True(MoveStickOnly(0, -1, stick));
        Show();

        Assert.Equal(0, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAStickPushedBeforeAMenuOpened_WhenItIsLetGoAndPushedAgain_ThenFocusMoves()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        _ = MoveStickOnly(0, -1);
        Show();

        MoveStick(0, 0);
        MoveStick(0, -1);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAScreenOpenedWithAKey_WhenTheKeyRepeats_ThenFocusStaysOnItsFirstRow()
    {
        Show();
        _ = SendKey(InputEventType.KeyDown, Key.DownArrow);
        Show();
        _isOtherScreen = true;
        Show();

        Assert.True(SendKey(InputEventType.KeyRepeat, Key.DownArrow));
        Show();

        Assert.Equal(0, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAScreenOpenedWithAKey_WhenAKeyIsPressedAndRepeats_ThenFocusMoves()
    {
        Show();
        _isOtherScreen = true;
        Show();

        _ = SendKey(InputEventType.KeyDown, Key.DownArrow);
        Show();
        _ = SendKey(InputEventType.KeyRepeat, Key.DownArrow);
        Show();

        Assert.Equal(2, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void WhenNoMenuIsShown_ThenTheGameGetsTheButtonsAndTheStick()
    {
        UiTestFrame.Begin(1920, 1080, 1);

        Assert.False(Send(InputEventType.GamepadButtonDown, GamepadButton.South));
        Assert.False(MoveStickOnly(1, 0));
    }

    [Fact]
    public void GivenAMenu_WhenButtonsArePressedAndLetGo_ThenTheGameGetsOnlyTheReleases()
    {
        Show();

        Assert.True(Send(InputEventType.GamepadButtonDown, GamepadButton.RightTrigger));
        Assert.True(MoveStickOnly(1, 0));
        Assert.False(Send(InputEventType.GamepadButtonUp, GamepadButton.RightTrigger));
        Assert.False(MoveStickOnly(0, 0));
    }

    [Theory]
    [InlineData(GamepadStick.Left)]
    [InlineData(GamepadStick.Right)]
    public void GivenAMenu_WhenAStickIsPushed_ThenFocusMovesAndNotTheGame(GamepadStick stick)
    {
        Show();

        var isForUi = MoveStickOnly(0, -1, stick);
        Show();

        Assert.True(isForUi);
        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAPushedStick_WhenTheOtherMovesALittle_ThenFocusStays()
    {
        Show();
        MoveStick(0, -1);

        _ = MoveStickOnly(0.1f, 0, GamepadStick.Right);
        MoveStick(0, -0.9f);

        Assert.Equal(1, GameUi.Screen.FocusedRow);
    }

    [Theory]
    [InlineData(GamepadStick.Left)]
    [InlineData(GamepadStick.Right)]
    public void GivenAFocusedRowThatOpensAScreen_WhenAStickIsPushedRight_ThenItIsPressed(GamepadStick stick)
    {
        Show();
        Press(GamepadButton.DownArrow);
        Press(GamepadButton.DownArrow);
        Press(GamepadButton.DownArrow);

        _ = MoveStickOnly(1, 0, stick);
        Show();

        Assert.Equal(ScreenRow, _pressedRow);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(ScreenRow, -1)]
    public void GivenAFocusedRow_WhenTheStickIsPushedSideways_ThenOnlyRightOpensAScreen(int row, float x)
    {
        Show();
        for (var i = 0; i < row; i++)
        {
            Press(GamepadButton.DownArrow);
        }

        MoveStick(x, 0);

        Assert.Equal(-1, _pressedRow);
    }

    [Theory]
    [InlineData(false, "↑↓ ←→ Enter Esc Q E")]
    [InlineData(true, "D-pad ←→ A B LB RB")]
    public void WhenADeviceIsUsed_ThenTheHintsAreForIt(bool isGamepad, string hints)
    {
        _ = isGamepad ? Send(InputEventType.GamepadButtonDown, GamepadButton.West) : SendKey(InputEventType.KeyDown, Key.W);

        string[] shown =
        [
            GetHint(GameUiAction.Move),
            GetHint(GameUiAction.Change),
            GetHint(GameUiAction.Confirm),
            GetHint(GameUiAction.Back),
            GetHint(GameUiAction.Previous),
            GetHint(GameUiAction.Next)
        ];

        Assert.Equal(hints, string.Join(' ', shown));
    }

    [Fact]
    public void GivenAFrenchLayout_WhenTheTabsHintsAreShown_ThenTheyAreItsKeys()
    {
        Assert.False(Input.Initialize().IsError);
        var characters = new char[KeyCharacters.Count];
        characters[(int)Key.Q] = 'a';
        characters[(int)Key.E] = 'e';
        Input.SetKeyCharacters(characters);

        string[] shown = [GetHint(GameUiAction.Previous), GetHint(GameUiAction.Next)];

        Input.Shutdown();
        Assert.Equal(["A", "E"], shown);
    }

    private static string GetHint(GameUiAction action)
    {
        return Utf8Strings.ToString(GameUi.GetKeyText(action));
    }

    private static bool SendKey(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool Send(InputEventType type, GamepadButton button)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = 1,
            GamepadButton = button
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static bool MoveStickOnly(
        float x,
        float y,
        GamepadStick stick = GamepadStick.Left)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = 1,
            GamepadStick = stick,
            StickPosition = new Vector2(x, y)
        };
        return Ui.HandleEvent(inputEvent);
    }

    private void MoveStick(float x, float y)
    {
        _ = MoveStickOnly(x, y);
        Show();
    }

    private void Press(GamepadButton button)
    {
        Assert.True(Send(InputEventType.GamepadButtonDown, button));
        Assert.False(Send(InputEventType.GamepadButtonUp, button));
        Show();
    }

    private void ShowFrames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Show();
        }
    }

    private void Show()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen(_isOtherScreen ? "Other"u8 : "Game"u8);
        GameUi.BeginTabs();
        for (var i = 0; i < 3; i++)
        {
            Ui.PushId(i);
            _tab = GameUi.Tab("Tab"u8, _tab == i) ? i : _tab;
            Ui.PopId();
        }

        GameUi.EndTabs();
        GameUi.BeginMenu();
        for (var i = 0; i < RowCount; i++)
        {
            Ui.PushId(i);
            ShowRow(i);
            Ui.PopId();
        }

        _isBack = GameUi.EndMenu("Back"u8);
        _isConfirmed = GameUi.Dialog(
            "Quit?"u8,
            "It starts over."u8,
            "Quit"u8,
            ref _isDialogOpen);
        GameUi.EndScreen();
    }

    private void ShowRow(int row)
    {
        if (row == VolumeRow)
        {
            var options = new GameUiMenuSliderOptions
            {
                Maximum = 100,
                Step = 10
            };
            _ = GameUi.MenuSlider("Volume"u8, ref _volume, options);
        }
        else if (row == ToggleRow)
        {
            _toggleChangeCount += GameUi.MenuToggle("Shake"u8, ref _isOn) ? 1 : 0;
        }
        else
        {
            var options = new GameUiMenuRowOptions { OpensScreen = row == ScreenRow };
            if (GameUi.MenuButton("Row"u8, options))
            {
                _pressedRow = row;
            }
        }
    }
}
