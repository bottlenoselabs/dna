// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private static void UpdatePause(ref DevUiTimeline timeline, ref StepClock clock)
    {
        timeline.IsPausedByTimeline &= clock.IsPaused;
        var isSwitched = timeline.IsPauseSwitched && !Multiplayer.IsClient;
        var isLeftPaused = !timeline.IsShown && timeline.IsPausedByTimeline;
        if (isSwitched || isLeftPaused)
        {
            clock.IsPaused = !clock.IsPaused;
            timeline.IsPausedByTimeline = clock.IsPaused;
        }

        timeline.IsPauseSwitched = false;
        timeline.IsGamePaused = clock.IsPaused;
        if (timeline.IsShown)
        {
            HoldShownFrame(ref timeline);
        }
    }

    private static void HoldShownFrame(ref DevUiTimeline timeline)
    {
        var isPausedOnAFrame = timeline.IsGamePaused && Profiler.TryGetFrame(timeline.FrameNumber, out _, out _);
        var isHeld = timeline.IsBlockSelected || isPausedOnAFrame;
        Profiler.HoldFrames(isHeld);
        if (isHeld)
        {
            timeline.LostCount = Profiler.CountLostEvents(timeline.FrameNumber);
        }
    }
}
