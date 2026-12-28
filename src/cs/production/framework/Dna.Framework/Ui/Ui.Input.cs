// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const long DoubleClickTicks = TimeSpan.TicksPerSecond / 2;
    private const float DoubleClickDistance = 4;

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        ref var state = ref State;
        if (!IsInitialized)
        {
            return false;
        }

        state.MousePixels = inputEvent.MousePosition;
        var isOverWindow = IsOverWindow(state.MousePixels / state.Scale);
        var isOverUi = isOverWindow || IsDialogShown(ref state);
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseWheel:
                state.WheelSoon += inputEvent.MouseWheel.Y;
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseButtonDown:
                state.FocusedId = 0;
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = true;
                    state.IsPressedSoon = true;
                    CountPress(ref state);
                }
                else if (inputEvent.MouseButton == MouseButton.Right)
                {
                    state.IsRightPressedSoon = true;
                }

                return isOverUi;
            case InputEventType.MouseButtonUp:
                var wasHeld = state.HeldId != 0;
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = false;
                    state.IsReleasedSoon = true;
                }

                return isOverWindow || wasHeld;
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

    private static void InitializeInput()
    {
        ref var state = ref State;
        state.MousePixels = new Vector2(-1);
        state.MousePosition = state.MousePixels;
        state.MouseMovement = Vector2.Zero;
        state.IsMouseDown = false;
        state.IsPressedSoon = false;
        state.IsReleasedSoon = false;
        state.IsPressed = false;
        state.IsReleased = false;
        state.IsRightPressedSoon = false;
        state.IsRightPressed = false;
        state.Time = TimeSpan.Zero;
        state.IsFirstOfTwoPressed = false;
        state.IsDoublePressedSoon = false;
        state.IsDoublePressed = false;
        state.WheelSoon = 0;
        state.Wheel = 0;
        state.WheelListBoxIdSoon = 0;
        state.WheelListBoxId = 0;
        state.HeldId = 0;
        state.Hover = default;
        InitializeFocus();
    }

    private static void BeginInput()
    {
        ref var state = ref State;
        var mousePosition = state.MousePixels / state.Scale;
        state.MouseMovement = mousePosition - state.MousePosition;
        state.MousePosition = mousePosition;
        state.IsPressed = state.IsPressedSoon;
        state.IsReleased = state.IsReleasedSoon;
        state.IsPressedSoon = false;
        state.IsReleasedSoon = false;
        state.IsRightPressed = state.IsRightPressedSoon;
        state.IsRightPressedSoon = false;
        state.IsDoublePressed = state.IsDoublePressedSoon;
        state.IsDoublePressedSoon = false;
        state.Wheel = state.WheelSoon;
        state.WheelSoon = 0;
        state.WheelListBoxId = state.WheelListBoxIdSoon;
        state.WheelListBoxIdSoon = 0;
        if (state.HeldId != 0 && !state.IsMouseDown && !state.IsReleased)
        {
            state.HeldId = 0;
        }

        BeginFocus();
    }

    private static void CountPress(ref UiState state)
    {
        var sinceLastPress = state.Time - state.LastPressTime;
        var fromLastPress = (state.MousePixels - state.LastPressPixels) / state.Scale;
        var isSecondOfTwo = state.IsFirstOfTwoPressed && sinceLastPress.Ticks <= DoubleClickTicks && fromLastPress.Length() <= DoubleClickDistance;
        state.IsDoublePressedSoon |= isSecondOfTwo;
        state.IsFirstOfTwoPressed = !isSecondOfTwo;
        state.LastPressTime = state.Time;
        state.LastPressPixels = state.MousePixels;
    }

    private static bool IsHovered(in UiRectangle rectangle)
    {
        ref var state = ref State;
        if (!IsInWindowUnderMouse() || !Contains(rectangle, state.MousePosition))
        {
            return false;
        }

        return state.Clips.IsEmpty || Contains(state.Clips[^1], state.MousePosition);
    }

    internal static bool Press(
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
