// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int TextCapacity = 256;

    public static bool TryGetWidgetNumbers(uint id, out Vector2 numbers)
    {
        return State.WidgetStates.TryGetValue(new(id), out numbers);
    }

    public static void SetWidgetNumbers(uint id, Vector2 numbers)
    {
        ref var state = ref State;
        var key = new HashKey<uint>(id);
        if (state.WidgetStates.IsFull && !state.WidgetStates.ContainsKey(key))
        {
            Checks.Fail("The Ui keeps the state of {0} widgets, as many as it was initialized for: give Ui.Initialize a larger count."u8, state.WidgetStates.Capacity);
            return;
        }

        _ = state.WidgetStates.Set(key, numbers);
    }

    private static void InitializeWidgetStates(int maximumStateCount)
    {
        ref var state = ref State;
        state.WidgetStates = HashMapBounded.Create<HashKey<uint>, Vector2>(Memory.Allocator, maximumStateCount);
        state.Text = StringBounded.Create(Memory.Allocator, TextCapacity);
        state.TypedSoon = StringBounded.Create(Memory.Allocator, TypedCapacity);
        state.Typed = StringBounded.Create(Memory.Allocator, TypedCapacity);
        state.TextFieldId = 0;
        state.IsTypingCancelled = false;
        state.IsMotionReduced = false;
        state.AreSettingsRead = false;
        state.SafeAreaPercent = GameUi.DefaultSafeAreaPercent;
        state.GameScreen = new GameUiScreen { Hint = StringBounded.Create(Memory.Allocator, GameUi.HintCapacity) };
    }

    private static void ShutdownWidgetStates()
    {
        ref var state = ref State;
        state.GameScreen.Hint.Destroy();
        state.GameScreen = default;
        state.Text.Destroy();
        state.TypedSoon.Destroy();
        state.Typed.Destroy();
        state.WidgetStates.Destroy();
        Input.IsTextWanted = false;
        state.Text = default;
        state.TypedSoon = default;
        state.Typed = default;
        state.WidgetStates = default;
    }
}
