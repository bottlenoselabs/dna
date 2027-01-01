// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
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
        state.IsRepeatIgnored = false;
        state.FocusArrows = UiFocusArrows.None;
        state.TabChangeSoon = UiTabChange.None;
        state.TabChange = UiTabChange.None;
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
        state.IsLeftSuperDown = false;
        state.IsRightSuperDown = false;
    }

    private static void BeginFocus()
    {
        ref var state = ref State;
        EndFocusThatWasntShown(ref state);
        state.IsFocusMoved = state.IsFocusMovedSoon;
        state.IsFocusMovedSoon = false;
        state.FocusArrows = UiFocusArrows.None;
        state.TabChange = state.TabChangeSoon;
        state.TabChangeSoon = UiTabChange.None;
        state.Keys = state.KeysSoon;
        state.KeysSoon = default;
        state.ContextMenuKeyId = state.ContextMenuKeyIdSoon;
        state.ContextMenuKeyIdSoon = 0;
        state.Focusable = default;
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
        if (isRepeat && state.IsRepeatIgnored)
        {
            return IsModalShown(ref state);
        }

        state.IsRepeatIgnored = false;
        if (!isRepeat && TryCancelLayer(ref state, key))
        {
            return true;
        }

        var tabChange = GetTabChange(ref state, key);
        if (!isRepeat && tabChange != UiTabChange.None)
        {
            state.TabChangeSoon = tabChange;
        }

        return HandleFocusKey(
            ref state,
            key,
            isRepeat) || IsModalShown(ref state);
    }

    private static UiTabChange GetTabChange(ref UiState state, Key key)
    {
        return key switch
        {
            Key.PageUp => UiTabChange.Previous,
            Key.PageDown => UiTabChange.Next,
            Key.Q when !IsTyping(ref state) => UiTabChange.Previous,
            Key.E when !IsTyping(ref state) => UiTabChange.Next,
            _ => UiTabChange.None
        };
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
            case Key.UpArrow when state.FocusArrows == UiFocusArrows.UpAndDown:
            case Key.LeftArrow when state.FocusArrows == UiFocusArrows.LeftAndRight:
                MoveFocus(ref state, GetNextFocusedId(ref state, true));
                return true;
            case Key.DownArrow when state.FocusArrows == UiFocusArrows.UpAndDown:
            case Key.RightArrow when state.FocusArrows == UiFocusArrows.LeftAndRight:
                MoveFocus(ref state, GetNextFocusedId(ref state, false));
                return true;
            case Key.Enter or Key.KeypadEnter when IsEnterForNewLine(ref state):
                return Type(ref state, '\n');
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
            case Key.LeftSuper:
                state.IsLeftSuperDown = isDown;
                break;
            case Key.RightSuper:
                state.IsRightSuperDown = isDown;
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
    }

    private static void EndFocusThatWasntShown(ref UiState state)
    {
        if (!state.Focusable.IsShown)
        {
            state.FocusedId = 0;
        }
    }

    public static void NoteNeighbor(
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

    private static bool IsFocusBlocked(ref UiState state)
    {
        if (state.LayerIndex < 0)
        {
            return state.FocusLayerId != 0;
        }

        ref readonly var layer = ref state.Layers[state.LayerIndex];
        return IsUnderModal(ref state, layer.Level) || (state.FocusLayerId != 0 && layer.Id != state.FocusLayerId);
    }

    public static bool Focus(uint id, out bool isFocused)
    {
        ref var state = ref State;
        if (IsFocusBlocked(ref state))
        {
            isFocused = false;
            return false;
        }

        if (state.IsNextFocused)
        {
            state.FocusedId = id;
            state.IsNextFocused = false;
        }

        isFocused = state.FocusedId == id;
        NoteNeighbor(
            ref state.Focusable,
            id,
            isFocused);
        if (isFocused && state.IsFocusMoved && state.LayerIndex >= 0)
        {
            state.TopOrder++;
            state.Layers[state.LayerIndex].Order = state.TopOrder;
        }

        return state.Keys.Id == id && state.Keys.IsPressed;
    }
}
