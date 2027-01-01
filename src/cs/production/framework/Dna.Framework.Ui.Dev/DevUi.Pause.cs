// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void UpdatePause(ref DevUiState state, ref StepClock clock)
    {
        ref var pause = ref state.Pause;
        var isOpen = state.Menu.IsShown || state.View != DevUiView.None;
        pause.IsPausedByDevUi &= clock.IsPaused;
        var isSwitched = isOpen && pause.IsSwitched && !Multiplayer.IsClient;
        var isLeftPaused = !isOpen && pause.IsPausedByDevUi;
        if (isSwitched || isLeftPaused)
        {
            clock.IsPaused = !clock.IsPaused;
            pause.IsPausedByDevUi = clock.IsPaused;
        }

        pause.IsSwitched = false;
        pause.IsGamePaused = clock.IsPaused;
        if (state.View != DevUiView.TimeHistory)
        {
            return;
        }

        if (isSwitched && !clock.IsPaused && state.Trap.Rate != DevUiTrapRate.Off)
        {
            LetGo(ref state.TimeHistory);
        }

        HoldShownFrame(state.TimeHistory);
    }
}
