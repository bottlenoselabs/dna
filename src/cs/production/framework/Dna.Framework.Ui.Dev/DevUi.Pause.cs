// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void UpdatePause(ref DevUiState state, ref StepClock clock)
    {
        ref var timeline = ref state.Timeline;
        timeline.IsPausedByTimeline &= clock.IsPaused;
        var isSwitched = timeline.IsPauseSwitched && !Multiplayer.IsClient;
        var isLeftPaused = !timeline.IsShown && timeline.IsPausedByTimeline;
        if (isSwitched || isLeftPaused)
        {
            clock.IsPaused = !clock.IsPaused;
            timeline.IsPausedByTimeline = clock.IsPaused;
        }

        if (isSwitched && !clock.IsPaused && state.Trap.Rate != DevUiTrapRate.Off)
        {
            LetGo(ref timeline);
        }

        timeline.IsPauseSwitched = false;
        timeline.IsGamePaused = clock.IsPaused;
        if (timeline.IsShown)
        {
            HoldShownFrame(timeline);
        }
    }
}
