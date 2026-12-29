// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    internal const int MaximumLayerCount = 64;

    public static void BeginLayer(uint id, in UiLayerOptions options)
    {
        ref var state = ref State;
        var index = FindOrAddLayer(ref state, id, options.Level);
        ref var layer = ref state.Layers[index];
        var isShownAgain = layer.LastFrame < state.FrameCount - 1;
        if (isShownAgain || (state.IsPressed && state.LayerUnderMouseId == id))
        {
            state.TopOrder++;
            layer.Order = state.TopOrder;
        }

        if (options.IsModal && !state.IsModal && !IsModalShown(ref state))
        {
            state.ReturnFocusId = state.FocusedId;
        }

        layer.LastFrame = state.FrameCount;
        layer.IsHidden = options.IsHidden;
        layer.IsModal = options.IsModal;
        layer.IsCancellable = options.IsCancellable;
        layer.OuterIndex = state.LayerIndex;
        state.LayerIndex = index;
        PushHash(id);
        StartQuadRun(index);
    }

    public static void EndLayer(in UiRectangle rectangle)
    {
        ref var state = ref State;
        if (state.LayerIndex < 0)
        {
            Checks.Fail("Ui.EndLayer was called without a Ui.BeginLayer."u8);
            return;
        }

        ref var layer = ref state.Layers[state.LayerIndex];
        layer.Rectangle = rectangle;
        state.LayerIndex = layer.OuterIndex;
        state.Ids.RemoveAt(state.Ids.Count - 1);
        StartQuadRun(state.LayerIndex);
    }

    public static bool IsLayerCancelled(uint id, UiLayerLevel level)
    {
        ref var state = ref State;
        var index = FindLayer(ref state, id, level);
        return index >= 0 && state.Layers[index].IsCancelled;
    }

    public static void HideLayer(uint id, UiLayerLevel level)
    {
        ref var state = ref State;
        var index = FindLayer(ref state, id, level);
        if (index >= 0)
        {
            state.Layers[index].LastFrame = -1;
        }
    }

    private static void InitializeLayers()
    {
        ref var state = ref State;
        state.Ids = default;
        state.Layers = default;
        state.LayerIndex = -1;
        state.TopOrder = 0;
        state.LayerUnderMouseId = 0;
        state.IsModal = false;
        state.ReturnFocusId = 0;
        state.FocusLayerId = 0;
        state.IsNextFocused = false;
    }

    private static void BeginLayers(ref UiState state)
    {
        var wasModal = state.IsModal;
        state.IsModal = false;
        state.ModalLevel = UiLayerLevel.Dock;
        var isFocusLayerShown = false;
        for (var i = state.Layers.Count - 1; i >= 0; i--)
        {
            ref var layer = ref state.Layers[i];
            if (layer.LastFrame != state.FrameCount - 1)
            {
                state.Layers.RemoveAt(i);
                continue;
            }

            layer.IsCancelled = layer.IsCancelledSoon;
            layer.IsCancelledSoon = false;
            isFocusLayerShown |= layer.Id == state.FocusLayerId;
            if (layer.IsModal)
            {
                state.IsModal = true;
                state.ModalLevel = (UiLayerLevel)Math.Max((int)state.ModalLevel, (int)layer.Level);
            }
        }

        if (wasModal && !state.IsModal)
        {
            state.FocusedId = state.ReturnFocusId;
            state.ReturnFocusId = 0;
        }

        if (!isFocusLayerShown)
        {
            state.FocusLayerId = 0;
        }

        state.IsNextFocused = false;
        state.LayerIndex = -1;
        state.Ids.Clear();
        state.LayerUnderMouseId = FindLayerIdAt(state.MousePosition, state.FrameCount - 1);
    }

    private static int FindLayer(
        ref UiState state,
        uint id,
        UiLayerLevel level)
    {
        for (var i = 0; i < state.Layers.Count; i++)
        {
            if (state.Layers[i].Id == id && state.Layers[i].Level == level)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindOrAddLayer(
        ref UiState state,
        uint id,
        UiLayerLevel level)
    {
        var index = FindLayer(ref state, id, level);
        if (index >= 0)
        {
            return index;
        }

        var layer = new UiLayer
        {
            Id = id,
            Level = level,
            LastFrame = -1
        };
        if (!state.Layers.Add(layer))
        {
            Checks.Fail("The Ui has {0} layers, as many as it can hold."u8, MaximumLayerCount);
        }

        return state.Layers.Count - 1;
    }

    private static uint FindLayerIdAt(Vector2 position, long frameCount)
    {
        ref var state = ref State;
        var top = -1;
        for (var i = 0; i < state.Layers.Count; i++)
        {
            ref readonly var layer = ref state.Layers[i];
            var isUnderMouse = layer.LastFrame == frameCount && !IsUnderModal(ref state, layer.Level) && IsUnder(layer, position);
            if (isUnderMouse && (top < 0 || IsOver(layer, state.Layers[top])))
            {
                top = i;
            }
        }

        return top < 0 ? 0 : state.Layers[top].Id;
    }

    private static bool TryCancelLayer(ref UiState state, Key key)
    {
        var isGameBack = key == Key.Backspace && GameUi.IsScreenShown(ref state) && !IsTyping(ref state);
        if (key != Key.Escape && !isGameBack)
        {
            return false;
        }

        var top = -1;
        for (var i = 0; i < state.Layers.Count; i++)
        {
            ref readonly var layer = ref state.Layers[i];
            var isShown = layer.IsCancellable && !layer.IsCancelledSoon && layer.LastFrame == state.FrameCount;
            if (isShown && (top < 0 || IsOver(layer, state.Layers[top])))
            {
                top = i;
            }
        }

        if (top < 0 || (isGameBack && state.Layers[top].Level != UiLayerLevel.GameScreen))
        {
            return false;
        }

        state.Layers[top].IsCancelledSoon = true;
        return true;
    }

    internal static bool IsUnderModal(ref UiState state, UiLayerLevel level)
    {
        return state.IsModal && level < state.ModalLevel;
    }

    private static bool IsModalShown(ref UiState state)
    {
        foreach (ref readonly var layer in state.Layers)
        {
            if (layer.IsModal && layer.LastFrame == state.FrameCount)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsOver(in UiLayer layer, in UiLayer other)
    {
        return layer.Level == other.Level ? layer.Order > other.Order : layer.Level > other.Level;
    }

    private static bool IsUnder(in UiLayer layer, Vector2 position)
    {
        var isClosing = !layer.IsModal && (layer.IsCancelledSoon || layer.IsCancelled);
        return !layer.IsHidden && !isClosing && Contains(layer.Rectangle, position);
    }

    private static bool IsOverLayer(Vector2 position)
    {
        ref var state = ref State;
        foreach (ref readonly var layer in state.Layers)
        {
            if (layer.LastFrame == state.FrameCount && IsUnder(layer, position))
            {
                return true;
            }
        }

        return false;
    }

    private static int CopyLayerQuads(Span<UiQuad> destination, int count)
    {
        ref var state = ref State;
        var previous = -1;
        while (true)
        {
            var next = -1;
            for (var i = 0; i < state.Layers.Count; i++)
            {
                ref readonly var layer = ref state.Layers[i];
                var isDrawn = layer.LastFrame == state.FrameCount && !layer.IsHidden;
                var isOverPrevious = previous < 0 || IsOver(layer, state.Layers[previous]);
                if (isDrawn && isOverPrevious && (next < 0 || IsOver(state.Layers[next], layer)))
                {
                    next = i;
                }
            }

            if (next < 0)
            {
                return count;
            }

            count = CopyQuadRuns(
                destination,
                count,
                next);
            previous = next;
        }
    }
}
