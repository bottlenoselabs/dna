// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GameUiControlsTests : IDisposable
{
    private const int JumpRow = 1;
    private const int ShootRow = 2;
    private const int OtherRow = 3;
    private const float FirstRowCenter = 40;
    private const float RowHeight = 64;

    private InputActions<ControlAction> _actions;
    private InputActions<ControlAction> _defaults;
    private bool _isBack;
    private bool _isDialogOpen;
    private bool _isConfirmed;
    private bool _isOtherRowHidden;

    public GameUiControlsTests()
    {
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(File.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
        _defaults.Add(ControlAction.Run, Key.D);
        _defaults.Add(ControlAction.Jump, Key.W);
        _defaults.Add(ControlAction.Jump, GamepadButton.West);
        _defaults.Add(ControlAction.Jump, GamepadButton.North);
        _defaults.Add(ControlAction.Shoot, MouseButton.Left);
        _defaults.Add(ControlAction.Shoot, GamepadButton.RightTrigger);
        _defaults.Add(ControlAction.Other, Key.F);
        _actions = _defaults;
    }

    public void Dispose()
    {
        GameUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
        File.IsPlayerDataKept = false;
        File.IsSafeMode = false;
        PlayerDataFolder.Delete();
    }

    [Fact]
    public void WhenARowIsFocused_ThenItsHintIsShown()
    {
        Focus(JumpRow);

        Assert.Equal("Jumps.", GetHint());
    }

    [Fact]
    public void GivenAKeyboard_WhenARowIsPressed_ThenItAsksForAKey()
    {
        Focus(JumpRow);

        PressKey(Key.Enter);

        Assert.Equal("Press the key or mouse button for Jump. It replaces W.", GetHint());
    }

    [Fact]
    public void GivenAGamepad_WhenARowIsPressed_ThenItAsksForAButton()
    {
        Focus(JumpRow);

        PressButton(GamepadButton.South);

        Assert.Equal("Press the button for Jump. It replaces X and Y.", GetHint());
    }

    [Theory]
    [InlineData(Key.Space, "Jump is now Space.")]
    [InlineData(Key.Tab, "Jump is now Tab.")]
    [InlineData(Key.DownArrow, "Jump is now Down arrow.")]
    [InlineData(Key.D, "Jump is now D. Run is now W.")]
    public void GivenAWaitingRow_WhenAKeyIsPressed_ThenItIsTheActionsKey(Key key, string hint)
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(key);
        Show();

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(key)));
        Assert.Equal(hint, GetHint());
        Assert.Equal(JumpRow, GameUi.Screen.FocusedRow);
        Assert.False(_isBack);
    }

    [Fact]
    public void GivenAFrenchLayout_WhenAKeyIsChosen_ThenItIsNamedAfterWhatIsPrintedOnIt()
    {
        Assert.False(Input.Initialize().IsError);
        var characters = new char[KeyCharacters.Count];
        characters[(int)Key.Q] = 'a';
        Input.SetKeyCharacters(characters);
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(Key.Q);
        Show();

        Input.Shutdown();
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.Q)));
        Assert.Equal("Jump is now A.", GetHint());
    }

    [Fact]
    public void GivenAWaitingRow_WhenTheKeyThatPressesRowsIsPressed_ThenItIsTheActionsKey()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(Key.Enter);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.Enter)));
        Assert.False(Ui.State.IsWaitingForControl);
    }

    [Fact]
    public void GivenAWaitingRow_WhenTheMouseIsPressed_ThenItIsTheActionsButton()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        var mouseDown = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Right
        };
        Assert.True(Ui.HandleEvent(mouseDown));
        Show();

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(MouseButton.Right)));
    }

    [Fact]
    public void GivenAWaitingRow_WhenTwoKeysArePressedInAFrame_ThenTheFirstIsUsed()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        Assert.True(SendKey(InputEventType.KeyDown, Key.Q));
        PressKey(Key.E);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.Q)));
    }

    [Fact]
    public void GivenARowPressedWithAKey_WhenTheKeyRepeats_ThenItStillWaits()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        Assert.True(SendKey(InputEventType.KeyRepeat, Key.Enter));
        Show();

        Assert.True(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    [Fact]
    public void GivenAWaitingRow_WhenEscIsPressed_ThenNothingChangesAndTheMenuStays()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(Key.Escape);

        Assert.False(_isBack);
        Assert.False(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
        Assert.Equal("Jumps.", GetHint());
    }

    [Fact]
    public void GivenAWaitingRow_WhenMenuIsPressedOnAGamepad_ThenNothingChanges()
    {
        Focus(JumpRow);
        PressButton(GamepadButton.South);

        PressButton(GamepadButton.Menu);

        Assert.False(_isBack);
        Assert.False(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Jump, true).IsSameAs(new InputControl(GamepadButton.West)));
    }

    [Theory]
    [InlineData(Key.CapsLock, "Caps Lock can't be used. Press another key, or Esc to cancel.")]
    [InlineData(Key.Grave, "` can't be used. Press another key, or Esc to cancel.")]
    public void GivenAWaitingRow_WhenAReservedKeyIsPressed_ThenItIsRefusedAndTheRowWaits(Key key, string hint)
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(key);

        Assert.Equal(hint, GetHint());
        Assert.True(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    [Fact]
    public void GivenARowWaitingForAKey_WhenAGamepadButtonIsPressed_ThenTheGamepadsControlChanges()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressButton(GamepadButton.East);

        Assert.True(GetControl(ControlAction.Jump, true).IsSameAs(new InputControl(GamepadButton.East)));
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
        Assert.Equal("Jump is now B.", GetHint());
    }

    [Fact]
    public void GivenARowThatIsFixedOnAGamepad_WhenItIsPressedThere_ThenItDoesNotWait()
    {
        Show();

        PressButton(GamepadButton.South);

        Assert.False(Ui.State.IsWaitingForControl);
        Assert.Equal("Always on the left stick.", GetHint());
    }

    [Fact]
    public void GivenAFixedRowWaitingForAKey_WhenAGamepadButtonIsPressed_ThenItIsRefusedAndTheRowWaits()
    {
        Show();
        PressKey(Key.Enter);

        PressButton(GamepadButton.East);

        Assert.Equal("Run can't be changed on a gamepad. Press another key, or Esc to cancel.", GetHint());
        Assert.True(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Run, true).IsNone);
    }

    [Fact]
    public void GivenAWaitingRow_WhenTheStickIsPushed_ThenFocusStaysAndTheRowWaits()
    {
        Focus(JumpRow);
        PressButton(GamepadButton.South);

        MoveStick(-1);

        Assert.Equal(JumpRow, GameUi.Screen.FocusedRow);
        Assert.True(Ui.State.IsWaitingForControl);
    }

    [Fact]
    public void GivenAWaitingRow_WhenTheMenuIsNoLongerShown_ThenTheGameGetsTheKeys()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        UiTestFrame.Begin(1920, 1080, 1);
        UiTestFrame.Begin(1920, 1080, 1);

        Assert.False(SendKey(InputEventType.KeyDown, Key.Q));
    }

    [Fact]
    public void GivenAWaitingRow_WhenItIsNoLongerShown_ThenTheOtherRowsCanBeUsed()
    {
        Focus(OtherRow);
        PressKey(Key.Enter);

        _isOtherRowHidden = true;
        Show();
        Show();
        PressKey(Key.UpArrow);

        Assert.False(Ui.State.IsWaitingForControl);
        Assert.Equal(ShootRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAChangedControl_WhenFocusMoves_ThenTheHintIsTheRows()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.D);

        PressKey(Key.DownArrow);

        Assert.Equal(ShootRow, GameUi.Screen.FocusedRow);
        Assert.Equal("Shoots.", GetHint());
        PressKey(Key.UpArrow);
        Assert.Equal("Jumps.", GetHint());
    }

    [Theory]
    [InlineData(Key.LeftSuper)]
    [InlineData(Key.RightSuper)]
    public void GivenAWaitingRow_WhenTheSystemsKeyIsPressed_ThenItIsRefused(Key key)
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(key);

        Assert.True(Ui.State.IsWaitingForControl);
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    [Fact]
    public void GivenARefusedKeyAndACancelledRow_WhenItIsPressedAgain_ThenItAsksForAKey()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.CapsLock);
        PressKey(Key.Escape);

        PressKey(Key.Enter);

        Assert.Equal("Press the key or mouse button for Jump. It replaces W.", GetHint());
    }

    [Fact]
    public void GivenAStickPushedWhileARowWaited_WhenItMovesALittle_ThenFocusStays()
    {
        Focus(JumpRow);
        PressButton(GamepadButton.South);
        MoveStick(-1);
        PressButton(GamepadButton.East);

        MoveStick(-0.9f);

        Assert.Equal(JumpRow, GameUi.Screen.FocusedRow);
    }

    [Fact]
    public void GivenAChangedKey_WhenAGamepadIsUsed_ThenTheHintIsTheRows()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.Space);

        PressButton(GamepadButton.LeftTrigger);

        Assert.Equal("Jumps.", GetHint());
    }

    [Fact]
    public void GivenAChangedControl_WhenAnotherMenuIsShown_ThenNoRowIsMarked()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.D);

        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Other"u8);
        GameUi.BeginMenu();
        _ = GameUi.MenuButton("Row"u8);
        GameUi.EndMenu();
        GameUi.EndScreen();
        Show();

        Assert.Equal(0u, GameUi.Screen.ControlChange.RowId);
    }

    [Fact]
    public void GivenAChangedControl_WhenTheGameStartsAgain_ThenItIsStillChanged()
    {
        File.IsPlayerDataKept = true;
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.D);

        _actions = _defaults;
        GameUi.ReadControls(ref _actions);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.D)));
        Assert.True(GetControl(ControlAction.Run, false).IsSameAs(new InputControl(Key.W)));
        Assert.True(GetControl(ControlAction.Jump, true).IsSameAs(new InputControl(GamepadButton.West)));
    }

    [Fact]
    public void GivenSafeMode_WhenControlsAreRead_ThenTheyAreTheDefaults()
    {
        File.IsPlayerDataKept = true;
        Assert.False(File.Replace(FileFolder.PlayerData, "controls.txt"u8, "1 Key Space\n"u8).IsError);
        File.IsSafeMode = true;

        GameUi.ReadControls(ref _actions);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    [Fact]
    public void GivenARecording_WhenAControlChanges_ThenItIsNotKept()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);

        PressKey(Key.Space);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.Space)));
        Assert.False(File.Exists(FileFolder.PlayerData, "controls.txt"u8));
    }

    [Fact]
    public void GivenNoFile_WhenControlsAreRead_ThenTheyAreTheDefaults()
    {
        File.IsPlayerDataKept = true;

        GameUi.ReadControls(ref _actions);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    [Fact]
    public void GivenChangedControls_WhenTheyAreReset_ThenOnlyTheShownDevicesAreAndTheyAreKept()
    {
        File.IsPlayerDataKept = true;
        Focus(JumpRow);
        PressButton(GamepadButton.South);
        PressButton(GamepadButton.East);
        PressKey(Key.Enter);
        PressKey(Key.Space);

        GameUi.ResetControls(ref _actions, _defaults);
        _actions = _defaults;
        GameUi.ReadControls(ref _actions);

        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
        Assert.True(GetControl(ControlAction.Jump, true).IsSameAs(new InputControl(GamepadButton.East)));
    }

    [Fact]
    public void GivenAChangedControl_WhenItsRowIsPressedAgain_ThenTheLineIsOnlyTheQuestion()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        PressKey(Key.D);
        Show();

        PressKey(Key.Enter);
        Show();

        Assert.Equal("Press the key or mouse button for Jump. It replaces D.", GetHint());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ShootRow)]
    public void GivenAnotherFocusedRow_WhenARowIsClickedInOneFrame_ThenItHasFocusWhileItWaits(int focusedRow)
    {
        Show();
        var row = GameUi.Screen.List.Position + new Vector2(20, FirstRowCenter + (JumpRow * RowHeight));
        SendMouse(InputEventType.MouseMove, row);
        Show();
        while (GameUi.Screen.FocusedRow != focusedRow)
        {
            PressKey(Key.DownArrow);
        }

        SendMouse(InputEventType.MouseButtonDown, row);
        SendMouse(InputEventType.MouseButtonUp, row);
        Show();
        Show();

        Assert.True(Ui.State.IsWaitingForControl);
        Assert.Equal(JumpRow, GameUi.Screen.FocusedRow);
        Assert.Equal("Press the key or mouse button for Jump. It replaces W.", GetHint());
    }

    [Fact]
    public void GivenAnActionWithoutAButton_WhenItGetsTheOnlyOneOfAnother_ThenTheLineSaysThatTheOtherIsNotSet()
    {
        Focus(OtherRow);
        PressButton(GamepadButton.South);

        PressButton(GamepadButton.RightTrigger);
        Show();

        Assert.Equal("Other is now Right trigger. Shoot is now not set.", GetHint());
    }

    [Fact]
    public void GivenAWaitingRow_WhenADialogOpens_ThenTheDialogGetsTheKeys()
    {
        Focus(JumpRow);
        PressKey(Key.Enter);
        _isDialogOpen = true;
        Show();
        Show();
        PressKey(Key.RightArrow);

        PressKey(Key.Enter);

        Assert.True(_isConfirmed);
        Assert.True(GetControl(ControlAction.Jump, false).IsSameAs(new InputControl(Key.W)));
    }

    private static void SendMouse(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = type == InputEventType.MouseMove ? MouseButton.None : MouseButton.Left,
            MousePosition = position,
            MouseMovement = type == InputEventType.MouseMove ? Vector2.One : Vector2.Zero
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static string GetHint()
    {
        return Encoding.UTF8.GetString(GameUi.Screen.Hint.AsUtf8());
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

    private static bool SendButton(InputEventType type, GamepadButton button)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = 1,
            GamepadButton = button
        };
        return Ui.HandleEvent(inputEvent);
    }

    private InputControl GetControl(ControlAction action, bool isGamepad)
    {
        return _actions.Table.GetControl((int)action, isGamepad, 0);
    }

    private void Focus(int row)
    {
        Show();
        for (var i = 0; i < row; i++)
        {
            PressKey(Key.DownArrow);
        }
    }

    private void PressKey(Key key)
    {
        Assert.True(SendKey(InputEventType.KeyDown, key));
        _ = SendKey(InputEventType.KeyUp, key);
        Show();
    }

    private void MoveStick(float y)
    {
        var stickMove = new InputEvent
        {
            Type = InputEventType.GamepadStickMove,
            Gamepad = 1,
            GamepadStick = GamepadStick.Left,
            StickPosition = new Vector2(0, y)
        };
        Assert.True(Ui.HandleEvent(stickMove));
        Show();
    }

    private void PressButton(GamepadButton button)
    {
        Assert.True(SendButton(InputEventType.GamepadButtonDown, button));
        _ = SendButton(InputEventType.GamepadButtonUp, button);
        Show();
    }

    private void Show()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        var run = new GameUiMenuControlOptions
        {
            Hint = "Runs."u8,
            FixedGamepadControl = "Left stick"u8,
            FixedGamepadHint = "Always on the left stick."u8
        };
        var jump = new GameUiMenuControlOptions { Hint = "Jumps."u8 };
        var shoot = new GameUiMenuControlOptions { Hint = "Shoots."u8 };
        ShowRow("Run"u8, ControlAction.Run, run);
        ShowRow("Jump"u8, ControlAction.Jump, jump);
        ShowRow("Shoot"u8, ControlAction.Shoot, shoot);
        if (!_isOtherRowHidden)
        {
            ShowRow("Other"u8, ControlAction.Other, default);
        }

        _isBack = GameUi.EndMenu("Back"u8);
        _isConfirmed = GameUi.Dialog(
            "Quit?"u8,
            "It starts over."u8,
            "Quit"u8,
            ref _isDialogOpen);
        GameUi.EndScreen();
    }

    private void ShowRow(
        StringSpan label,
        ControlAction action,
        in GameUiMenuControlOptions options)
    {
        GameUi.MenuControl(
            label,
            ref _actions,
            action,
            options);
    }
}
