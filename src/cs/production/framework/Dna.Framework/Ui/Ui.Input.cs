// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    public static bool HandleEvent(in InputEvent inputEvent)
    {
        ref var state = ref State;
        if (!IsInitialized)
        {
            return false;
        }

        state.MousePixels = inputEvent.MousePosition;
        var isOverUi = IsOverWindow(state.MousePixels / state.Scale);
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseWheel:
                state.WheelSoon += inputEvent.MouseWheel.Y;
                return isOverUi || state.HeldId != 0;
            case InputEventType.MouseButtonDown:
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = true;
                    state.IsPressedSoon = true;
                }

                return isOverUi;
            case InputEventType.MouseButtonUp:
                var wasHeld = state.HeldId != 0;
                if (inputEvent.MouseButton == MouseButton.Left)
                {
                    state.IsMouseDown = false;
                    state.IsReleasedSoon = true;
                }

                return isOverUi || wasHeld;
            case InputEventType.KeyDown:
                if (inputEvent.Key != Key.Escape || state.OpenPopupId == 0)
                {
                    return false;
                }

                ClosePopup();
                return true;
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
        state.WheelSoon = 0;
        state.Wheel = 0;
        state.HeldId = 0;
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
        state.Wheel = state.WheelSoon;
        state.WheelSoon = 0;
        if (state.HeldId != 0 && !state.IsMouseDown && !state.IsReleased)
        {
            state.HeldId = 0;
        }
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

    private static bool Press(
        uint id,
        in UiRectangle rectangle,
        out bool isHovered,
        out bool isHeld)
    {
        ref var state = ref State;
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
