// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const long DoubleClickTicks = TimeSpan.TicksPerSecond / 2;
    private const float DoubleClickDistance = 4;
    private const int MaximumPressesPerFrame = 32;

    public static bool IsGamepadUsed => State.LastGamepad != 0;

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        ref var state = ref State;
        if (!IsInitialized)
        {
            return false;
        }

        state.MousePixels = inputEvent.MousePosition;
        state.LastGamepad = GetLastGamepad(state.LastGamepad, inputEvent);
        var isOverUi = IsOverLayer(state.MousePixels / state.Scale) || IsModalShown(ref state);
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseWheel:
                state.WheelSoon += inputEvent.MouseWheel.Y;
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseButtonDown:
                state.FocusedId = 0;
                NotePress(
                    ref state,
                    inputEvent.MouseButton,
                    isOverUi);
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = true;
                    AddPress(ref state);
                }
                else if (inputEvent.MouseButton == MouseButton.Right)
                {
                    state.IsRightPressedSoon = true;
                }

                return isOverUi;
            case InputEventType.MouseButtonUp:
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = false;
                    state.IsReleasedSoon = true;
                }

                return TakePressOnUi(ref state, inputEvent.MouseButton);
            case InputEventType.KeyDown:
                return HandleKeyDown(
                    ref state,
                    inputEvent.Key,
                    false);
            case InputEventType.KeyRepeat:
                return HandleKeyDown(
                    ref state,
                    inputEvent.Key,
                    true);
            case InputEventType.Text:
                return Type(ref state, inputEvent.Character);
            case InputEventType.TextCommand:
                return CommandText(ref state, inputEvent.TextCommand);
            case InputEventType.KeyUp:
                TrackModifiers(
                    ref state,
                    inputEvent.Key,
                    false);
                return false;
            default:
                return false;
        }
    }

    private static int GetLastGamepad(int lastGamepad, in InputEvent inputEvent)
    {
        return inputEvent.Type switch
        {
            InputEventType.GamepadAdded when lastGamepad != 0 => lastGamepad,
            InputEventType.GamepadAdded or InputEventType.GamepadButtonDown => inputEvent.Gamepad,
            InputEventType.GamepadStickMove when inputEvent.StickPosition != Vector2.Zero => inputEvent.Gamepad,
            InputEventType.GamepadRemoved when inputEvent.Gamepad == lastGamepad => 0,
            InputEventType.KeyDown or InputEventType.MouseButtonDown => 0,
            InputEventType.MouseMove when inputEvent.MouseMovement != Vector2.Zero => 0,
            InputEventType.MouseWheel when inputEvent.MouseWheel != Vector2.Zero => 0,
            _ => lastGamepad
        };
    }

    private static void InitializeInput()
    {
        ref var state = ref State;
        state.MousePixels = new Vector2(-1);
        state.MousePosition = state.MousePixels;
        state.MouseMovement = Vector2.Zero;
        state.IsMouseDown = false;
        state.ButtonsPressedOnUi = 0;
        state.PressCountSoon = 0;
        state.NearPressesSoon = 0;
        state.IsReleasedSoon = false;
        state.IsPressed = false;
        state.IsReleased = false;
        state.IsRightPressedSoon = false;
        state.IsRightPressed = false;
        state.Time = TimeSpan.Zero;
        state.IsFirstOfTwoPressed = false;
        state.IsDoublePressed = false;
        state.WheelSoon = 0;
        state.Wheel = 0;
        state.HeldId = 0;
        state.LastGamepad = 0;
        InitializeFocus();
    }

    private static void BeginInput()
    {
        ref var state = ref State;
        var mousePosition = state.MousePixels / state.Scale;
        state.MouseMovement = mousePosition - state.MousePosition;
        state.MousePosition = mousePosition;
        TakePresses(ref state);
        state.IsReleased = state.IsReleasedSoon;
        state.IsReleasedSoon = false;
        state.IsRightPressed = state.IsRightPressedSoon;
        state.IsRightPressedSoon = false;
        state.Wheel = state.WheelSoon;
        state.WheelSoon = 0;
        if (state.HeldId != 0 && !state.IsMouseDown && !state.IsReleased)
        {
            state.HeldId = 0;
        }

        BeginFocus();
    }

    internal static void NotePress(
        ref UiState state,
        MouseButton button,
        bool isOnUi)
    {
        _ = TakePressOnUi(ref state, button);
        if (isOnUi)
        {
            state.ButtonsPressedOnUi |= 1U << (int)button;
        }
    }

    private static bool TakePressOnUi(ref UiState state, MouseButton button)
    {
        var buttonFlag = 1U << (int)button;
        var wasOnUi = (state.ButtonsPressedOnUi & buttonFlag) != 0;
        state.ButtonsPressedOnUi &= ~buttonFlag;
        return wasOnUi;
    }

    private static void AddPress(ref UiState state)
    {
        var fromLastPress = (state.MousePixels - state.LastPressPixels) / state.Scale;
        var isNear = fromLastPress.Length() <= DoubleClickDistance;
        state.LastPressPixels = state.MousePixels;
        if (state.PressCountSoon == MaximumPressesPerFrame)
        {
            return;
        }

        state.NearPressesSoon |= isNear ? 1U << state.PressCountSoon : 0;
        state.PressCountSoon++;
    }

    private static void TakePresses(ref UiState state)
    {
        state.IsPressed = state.PressCountSoon > 0;
        state.IsDoublePressed = false;
        for (var i = 0; i < state.PressCountSoon; i++)
        {
            var isSoon = (state.Time - state.LastPressTime).Ticks <= DoubleClickTicks;
            var isNear = (state.NearPressesSoon & (1U << i)) != 0;
            var isSecondOfTwo = state.IsFirstOfTwoPressed && isSoon && isNear;
            state.IsDoublePressed |= isSecondOfTwo;
            state.IsFirstOfTwoPressed = !isSecondOfTwo;
            state.LastPressTime = state.Time;
        }

        state.PressCountSoon = 0;
        state.NearPressesSoon = 0;
    }

    public static bool IsHovered(in UiRectangle rectangle)
    {
        ref var state = ref State;
        var isInLayerUnderMouse = state.LayerIndex >= 0 && state.Layers[state.LayerIndex].Id == state.LayerUnderMouseId;
        if (!isInLayerUnderMouse || !Contains(rectangle, state.MousePosition))
        {
            return false;
        }

        return state.Clips.IsEmpty || Contains(state.Clips[^1], state.MousePosition);
    }

    public static bool Press(
        uint id,
        in UiRectangle rectangle,
        out bool isHovered,
        out bool isHeld)
    {
        ref var state = ref State;
        NoteIfWanted(id, rectangle);
        isHovered = IsHovered(rectangle) && (state.HeldId == 0 || state.HeldId == id);
        if (isHovered && state.IsPressed)
        {
            state.HeldId = id;
        }

        isHeld = state.HeldId == id;
        if (!isHeld || !state.IsReleased)
        {
            return false;
        }

        state.HeldId = 0;
        return isHovered;
    }
}
