// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float ControlFocusOffset = 1;
    private const float RowFocusOffset = -2;

    public static Key FocusKey
    {
        get => State.FocusKey;
        set => State.FocusKey = value;
    }

    private static void InitializeFocus()
    {
        ref var state = ref State;
        state.FocusKey = Key.Tab;
        state.FocusedId = 0;
        state.FirstFocusableId = 0;
        state.LastFocusableId = 0;
        state.BeforeFocusedId = 0;
        state.AfterFocusedId = 0;
        state.IsFocusedShown = false;
        state.IsFocusMovedSoon = false;
        state.IsFocusMoved = false;
        state.KeyPressedIdSoon = 0;
        state.KeyPressedId = 0;
        state.IsLeftShiftDown = false;
        state.IsRightShiftDown = false;
    }

    private static void BeginFocus()
    {
        ref var state = ref State;
        EndFocusThatWasntShown(ref state);
        state.IsFocusMoved = state.IsFocusMovedSoon;
        state.IsFocusMovedSoon = false;
        state.KeyPressedId = state.KeyPressedIdSoon;
        state.KeyPressedIdSoon = 0;
        state.FirstFocusableId = 0;
        state.LastFocusableId = 0;
        state.BeforeFocusedId = 0;
        state.AfterFocusedId = 0;
        state.IsFocusedShown = false;
    }

    private static bool HandleKeyDown(
        ref UiState state,
        Key key,
        bool isRepeat)
    {
        TrackShift(
            ref state,
            key,
            true);
        if (key == Key.Escape && !isRepeat && state.OpenPopupId != 0)
        {
            ClosePopup();
            return true;
        }

        EndFocusThatWasntShown(ref state);
        if (state.FocusedId == 0)
        {
            var isStarted = !isRepeat && key != Key.None && key == state.FocusKey && state.FirstFocusableId != 0;
            if (isStarted)
            {
                MoveFocus(ref state, state.FirstFocusableId);
            }

            return isStarted;
        }

        switch (key)
        {
            case Key.Escape:
                if (!isRepeat)
                {
                    state.FocusedId = 0;
                }

                return true;
            case Key.Tab:
                MoveFocus(ref state, GetNextFocusedId(ref state));
                return true;
            case Key.Enter:
            case Key.KeypadEnter:
            case Key.Space:
                if (!isRepeat)
                {
                    state.KeyPressedIdSoon = state.FocusedId;
                }

                return true;
            default:
                return false;
        }
    }

    private static void TrackShift(
        ref UiState state,
        Key key,
        bool isDown)
    {
        if (key == Key.LeftShift)
        {
            state.IsLeftShiftDown = isDown;
        }
        else if (key == Key.RightShift)
        {
            state.IsRightShiftDown = isDown;
        }
    }

    private static uint GetNextFocusedId(ref UiState state)
    {
        if (state.IsLeftShiftDown || state.IsRightShiftDown)
        {
            return state.BeforeFocusedId != 0 ? state.BeforeFocusedId : state.LastFocusableId;
        }

        return state.AfterFocusedId != 0 ? state.AfterFocusedId : state.FirstFocusableId;
    }

    private static void MoveFocus(ref UiState state, uint id)
    {
        if (state.IsFocusMovedSoon)
        {
            return;
        }

        state.FocusedId = id;
        state.IsFocusedShown = true;
        state.IsFocusMovedSoon = true;
        if (state.OpenPopupId != 0)
        {
            ClosePopup();
        }
    }

    private static void EndFocusThatWasntShown(ref UiState state)
    {
        if (!state.IsFocusedShown)
        {
            state.FocusedId = 0;
        }
    }

    private static bool Focus(
        uint id,
        in UiRectangle rectangle,
        out bool isFocused)
    {
        ref var state = ref State;
        isFocused = state.FocusedId == id;
        if (state.FirstFocusableId == 0)
        {
            state.FirstFocusableId = id;
        }

        if (isFocused)
        {
            state.IsFocusedShown = true;
            state.BeforeFocusedId = state.LastFocusableId;
        }
        else if (state.IsFocusedShown && state.AfterFocusedId == 0)
        {
            state.AfterFocusedId = id;
        }

        state.LastFocusableId = id;
        if (isFocused && state.IsFocusMoved)
        {
            ref var window = ref state.Windows[state.WindowIndex];
            state.TopOrder++;
            window.Order = state.TopOrder;
            ScrollTo(ref window, rectangle);
        }

        return state.KeyPressedId == id;
    }

    private static void ScrollTo(ref UiWindow window, in UiRectangle rectangle)
    {
        var top = window.Position.Y + UiSizes.HeaderHeight + WindowPadding;
        var bottom = window.Position.Y + window.Size.Y - WindowPadding;
        var hiddenAbove = top - rectangle.Position.Y;
        var hiddenBelow = rectangle.Position.Y + rectangle.Size.Y - bottom;
        if (hiddenAbove > 0)
        {
            window.Scroll -= hiddenAbove;
        }
        else if (hiddenBelow > 0)
        {
            window.Scroll += hiddenBelow;
        }
    }

    private static void AddFocusOutline(
        in UiRectangle rectangle,
        float radius,
        float offset)
    {
        var outside = offset + UiSizes.FocusWidth;
        var outline = new UiRectangle
        {
            Position = rectangle.Position - new Vector2(outside),
            Size = rectangle.Size + new Vector2(outside * 2)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(radius + outside),
            BorderWidth = UiSizes.FocusWidth,
            BorderColor = UiColors.Accent
        };
        AddRectangle(outline, UiColors.Accent with { W = 0 }, options);
    }
}
