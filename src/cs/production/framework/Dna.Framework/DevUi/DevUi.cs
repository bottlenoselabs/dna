// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class DevUi
{
    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (!Profiler.IsEnabled || !Ui.IsInitialized)
        {
            return false;
        }

        if (inputEvent.Type != InputEventType.KeyDown || inputEvent.Key != Key.Grave)
        {
            return false;
        }

        ref var timeline = ref Ui.State.Timeline;
        SwitchTimeline(ref timeline, !timeline.IsShown);
        return true;
    }

    public static void Show(in GpuViewport gameArea)
    {
        if (!Profiler.IsEnabled || !Ui.IsInitialized)
        {
            return;
        }

        if (Ui.IsInLayer || !Ui.State.Clips.IsEmpty)
        {
            Checks.Fail("DevUi.Show goes outside any window, menu, game screen or Ui.PushClip."u8);
            return;
        }

        if (!Ui.State.Timeline.IsShown)
        {
            return;
        }

        Profiler.Begin("DevUi"u8);
        ShowTimeline(ref Ui.State, gameArea);
        Profiler.End();
    }
}
