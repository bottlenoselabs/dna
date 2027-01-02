// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void SwitchView(ref DevUiState state, DevUiView view)
    {
        state.View = view;
        state.HasViewHadAKeyDown = false;
        state.MemoryBudgets = default;
        state.MemoryHistory = default;
        state.TimeHistory = default;
        Profiler.SetShownFrame(0);
        HoldShownFrame(state.TimeHistory);
        RecordIfWanted(state);
    }

    private static void GoBackToMenu(ref DevUiState state)
    {
        var row = state.View switch
        {
            DevUiView.MemoryBudgets => MemoryBudgetsRow,
            DevUiView.MemoryHistory => MemoryHistoryRow,
            _ => TimeHistoryRow
        };
        SwitchView(ref state, DevUiView.None);
        ShowProfileInMenu(ref state.Menu, row);
    }

    private static void HandleViewKey(
        ref DevUiState state,
        Key key,
        bool isRepeated)
    {
        state.HasViewHadAKeyDown |= !isRepeated;
        if (!state.HasViewHadAKeyDown)
        {
            return;
        }

        if (key == Key.Escape)
        {
            GoBackToMenu(ref state);
            return;
        }

        var isOfMemory = state.View is DevUiView.MemoryBudgets or DevUiView.MemoryHistory;
        if (key == Key.C && !isRepeated && isOfMemory)
        {
            TakeSnapshot(ref state);
        }

        switch (state.View)
        {
            case DevUiView.TimeHistory:
                HandleTimeHistoryKey(ref state.TimeHistory, key, isRepeated);
                break;
            case DevUiView.MemoryBudgets:
                HandleMemoryBudgetsKey(ref state.MemoryBudgets, key);
                break;
            case DevUiView.MemoryHistory:
                HandleMemoryHistoryKey(ref state, key, isRepeated);
                break;
        }
    }

    private static void AddPaused(ref Vector2 position)
    {
        if (State.Pause.IsGamePaused)
        {
            AddHeaderText(ref position, "Paused"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
        }
    }

    private static void AddViewHints(ref Vector2 position)
    {
        if (!Multiplayer.IsClient)
        {
            AddPauseHint(ref position);
        }

        AddHint(
            ref position,
            "Esc"u8,
            "B"u8,
            "Back"u8);
        AddHint(
            ref position,
            Input.GetKeyName(Key.Grave),
            "L3+R3"u8,
            "Close"u8);
    }
}
