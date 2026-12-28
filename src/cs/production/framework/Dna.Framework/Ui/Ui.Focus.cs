// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float ControlFocusOffset = 1;
    private const float RowFocusOffset = -2;
    private const float ThumbFocusOffset = 2;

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
        state.Focusable = default;
        state.IsFocusMovedSoon = false;
        state.IsFocusMoved = false;
        state.KeysSoon = default;
        state.Keys = default;
        state.ContextMenuKeyIdSoon = 0;
        state.ContextMenuKeyId = 0;
        state.IsLeftShiftDown = false;
        state.IsRightShiftDown = false;
        state.IsLeftAltDown = false;
        state.IsRightAltDown = false;
        state.IsLeftControlDown = false;
        state.IsRightControlDown = false;
    }

    private static void BeginFocus()
    {
        ref var state = ref State;
        EndFocusThatWasntShown(ref state);
        state.IsFocusMoved = state.IsFocusMovedSoon;
        state.IsFocusMovedSoon = false;
        state.Keys = state.KeysSoon;
        state.KeysSoon = default;
        state.ContextMenuKeyId = state.ContextMenuKeyIdSoon;
        state.ContextMenuKeyIdSoon = 0;
        state.Focusable = default;
        state.IsHighlightedChosen = false;
    }

    private static bool HandleKeyDown(
        ref UiState state,
        Key key,
        bool isRepeat)
    {
        TrackModifiers(
            ref state,
            key,
            true);
        if (key == Key.Escape && !isRepeat && state.OpenPopupId != 0)
        {
            if (IsPopoverOpen(ref state) && state.FocusedId != 0)
            {
                state.FocusedId = state.PopoverId;
            }

            ClosePopup();
            return true;
        }

        var isDialogShown = IsDialogShown(ref state);
        var isGameBack = key == Key.Backspace && GameUi.IsScreenShown(ref state);
        if ((key == Key.Escape || isGameBack) && !isRepeat && isDialogShown)
        {
            state.IsDialogCancelledSoon = true;
            return true;
        }

        if (!isRepeat && GameUi.IsScreenShown(ref state))
        {
            GameUi.ChooseTab(ref state, key);
        }

        return HandleFocusKey(
            ref state,
            key,
            isRepeat) || isDialogShown;
    }

    private static bool HandleFocusKey(
        ref UiState state,
        Key key,
        bool isRepeat)
    {
        EndFocusThatWasntShown(ref state);
        if (state.FocusedId == 0)
        {
            var isStarted = !isRepeat && key != Key.None && key == state.FocusKey && state.Focusable.FirstId != 0;
            if (isStarted)
            {
                MoveFocus(ref state, state.Focusable.FirstId);
            }

            return isStarted;
        }

        switch (key)
        {
            case Key.Escape:
                if (!isRepeat)
                {
                    state.IsTypingCancelled = IsTyping(ref state);
                    state.FocusedId = 0;
                }

                return true;
            case Key.Tab when IsTabForCommand(ref state):
                GetKeysOfFocused(ref state).IsTabPressed = true;
                return true;
            case Key.Tab:
                MoveFocus(ref state, GetNextFocusedId(ref state, state.IsLeftShiftDown || state.IsRightShiftDown));
                return true;
            case Key.UpArrow or Key.LeftArrow when GameUi.MovesFocus(ref state, key):
                MoveFocus(ref state, GetNextFocusedId(ref state, true));
                return true;
            case Key.DownArrow or Key.RightArrow when GameUi.MovesFocus(ref state, key):
                MoveFocus(ref state, GetNextFocusedId(ref state, false));
                return true;
            case Key.Enter:
            case Key.KeypadEnter:
            case Key.Space:
                if (!isRepeat)
                {
                    ref var keys = ref GetKeysOfFocused(ref state);
                    keys.IsPressed = true;
                    keys.IsEnterPressed |= key != Key.Space;
                }

                return true;
            case Key.LeftArrow:
                AddArrow(ref state, new Vector2(-1, 0));
                return true;
            case Key.RightArrow:
                AddArrow(ref state, new Vector2(1, 0));
                return true;
            case Key.UpArrow:
                AddArrow(ref state, new Vector2(0, -1));
                return true;
            case Key.DownArrow:
                AddArrow(ref state, new Vector2(0, 1));
                return true;
            case Key.Home:
                PressHomeOrEnd(ref state).IsHomePressed = true;
                return true;
            case Key.End:
                PressHomeOrEnd(ref state).IsEndPressed = true;
                return true;
            case Key.Backspace when IsTyping(ref state):
                PressDeleting(ref state).BackspaceCount++;
                return true;
            case Key.Delete when IsTyping(ref state):
                PressDeleting(ref state).DeleteCount++;
                return true;
            case Key.F10 when state.IsLeftShiftDown || state.IsRightShiftDown:
            case Key.Menu:
                if (!isRepeat)
                {
                    state.ContextMenuKeyIdSoon = state.FocusedId;
                }

                return true;
            default:
                return IsTyping(ref state);
        }
    }

    private static void TrackModifiers(
        ref UiState state,
        Key key,
        bool isDown)
    {
        switch (key)
        {
            case Key.LeftShift:
                state.IsLeftShiftDown = isDown;
                break;
            case Key.RightShift:
                state.IsRightShiftDown = isDown;
                break;
            case Key.LeftAlt:
                state.IsLeftAltDown = isDown;
                break;
            case Key.RightAlt:
                state.IsRightAltDown = isDown;
                break;
            case Key.LeftControl:
                state.IsLeftControlDown = isDown;
                break;
            case Key.RightControl:
                state.IsRightControlDown = isDown;
                break;
        }
    }

    private static bool IsWordKeyDown(ref UiState state)
    {
        return state.IsLeftAltDown || state.IsRightAltDown || state.IsLeftControlDown || state.IsRightControlDown;
    }

    private static ref UiKeys GetKeysOfFocused(ref UiState state)
    {
        if (state.KeysSoon.Id != state.FocusedId)
        {
            state.KeysSoon = new UiKeys { Id = state.FocusedId };
        }

        return ref state.KeysSoon;
    }

    private static void AddArrow(ref UiState state, Vector2 direction)
    {
        ref var keys = ref GetKeysOfFocused(ref state);
        keys.Arrows += direction;
        keys.IsShiftDown = state.IsLeftShiftDown || state.IsRightShiftDown;
        keys.IsByWord = IsWordKeyDown(ref state);
    }

    private static ref UiKeys PressDeleting(ref UiState state)
    {
        ref var keys = ref GetKeysOfFocused(ref state);
        keys.IsByWord = IsWordKeyDown(ref state);
        return ref keys;
    }

    private static ref UiKeys PressHomeOrEnd(ref UiState state)
    {
        ref var keys = ref GetKeysOfFocused(ref state);
        keys.IsShiftDown = state.IsLeftShiftDown || state.IsRightShiftDown;
        return ref keys;
    }

    private static uint GetNextFocusedId(ref UiState state, bool isBackward)
    {
        ref readonly var focusable = ref state.Focusable;
        if (isBackward)
        {
            return focusable.BeforeId != 0 ? focusable.BeforeId : focusable.LastId;
        }

        return focusable.AfterId != 0 ? focusable.AfterId : focusable.FirstId;
    }

    private static void MoveFocus(ref UiState state, uint id)
    {
        if (state.IsFocusMovedSoon)
        {
            return;
        }

        state.FocusedId = id;
        state.Focusable.IsShown = true;
        state.IsFocusMovedSoon = true;
        if (state.OpenPopupId != 0 && !IsPopoverOpen(ref state))
        {
            ClosePopup();
        }
    }

    private static void EndFocusThatWasntShown(ref UiState state)
    {
        if (!state.Focusable.IsShown)
        {
            state.FocusedId = 0;
        }
    }

    internal static void NoteNeighbor(
        ref UiNeighbors neighbors,
        uint id,
        bool isTheOneTheyreAround)
    {
        if (neighbors.FirstId == 0)
        {
            neighbors.FirstId = id;
        }

        if (isTheOneTheyreAround)
        {
            neighbors.IsShown = true;
            neighbors.BeforeId = neighbors.LastId;
        }
        else if (neighbors.IsShown && neighbors.AfterId == 0)
        {
            neighbors.AfterId = id;
        }

        neighbors.LastId = id;
    }

    internal static bool Focus(uint id, out bool isFocused)
    {
        ref var state = ref State;
        if (IsBlockedByDialog(ref state) || IsBlockedByPopover(ref state))
        {
            isFocused = false;
            return false;
        }

        if (state.IsFocusMovingIntoPopover && state.IsInPopover)
        {
            state.FocusedId = id;
            state.IsFocusMovingIntoPopover = false;
        }

        isFocused = state.FocusedId == id;
        NoteNeighbor(
            ref state.Focusable,
            id,
            isFocused);
        if (isFocused && state.IsFocusMoved)
        {
            state.TopOrder++;
            state.Windows[state.WindowIndex].Order = state.TopOrder;
        }

        return state.Keys.Id == id && state.Keys.IsPressed;
    }

    private static bool Focus(
        uint id,
        in UiRectangle rectangle,
        out bool isFocused)
    {
        ref var state = ref State;
        var isKeyPressed = Focus(id, out isFocused);
        if (isFocused && state.IsFocusMoved)
        {
            ScrollTo(ref state.Windows[state.WindowIndex], rectangle);
        }

        ref var item = ref GetLayout(ref state).LastItem;
        item.Rectangle = rectangle;
        item.Id = id;
        item.IsFocused = isFocused;
        return isKeyPressed;
    }

    private static void ScrollTo(ref UiWindow window, in UiRectangle rectangle)
    {
        var titleHeight = window.IsPopup || window.IsDocked ? 0 : Sizes.HeaderHeight;
        var padding = window.IsPopup ? window.Padding : WindowPadding;
        var top = window.Position.Y + titleHeight + padding;
        var bottom = window.Position.Y + window.Size.Y - padding;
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
        AddFocusOutline(
            rectangle,
            radius,
            offset,
            Colors.Accent);
    }

    private static void AddFocusOutline(
        in UiRectangle rectangle,
        float radius,
        float offset,
        Vector4 color)
    {
        var outside = offset + Sizes.FocusWidth;
        var outline = new UiRectangle
        {
            Position = rectangle.Position - new Vector2(outside),
            Size = rectangle.Size + new Vector2(outside * 2)
        };
        AddFocusOutline(
            outline,
            UiCorners.CreateRound(radius + outside),
            color);
    }

    private static void AddFocusOutline(
        in UiRectangle outline,
        in UiCorners corners,
        Vector4 color)
    {
        var options = new UiRectangleOptions
        {
            Corners = corners,
            BorderWidth = Sizes.FocusWidth,
            BorderColor = color
        };
        AddRectangle(outline, color with { W = 0 }, options);
    }
}
