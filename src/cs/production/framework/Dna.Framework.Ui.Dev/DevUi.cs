// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class DevUi
{
    private static DevUiState* _state;

    internal static ref DevUiState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = Memory.GetSharedState<DevUiState>("DevUi"u8, out _);
                }

                return ref *_state;
            }
        }
    }

    public static void Shutdown()
    {
        if (!Profiler.IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        SwitchTimeline(ref state.Timeline, false);
        state.Timeline = default;
        state.Kinds.Numbers.Destroy();
        state.Kinds = default;
    }

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (!Profiler.IsEnabled || !Ui.IsInitialized)
        {
            return false;
        }

        ref var timeline = ref State.Timeline;
        if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Grave)
        {
            SwitchTimeline(ref timeline, !timeline.IsShown);
            return true;
        }

        if (!timeline.IsFocused)
        {
            return false;
        }

        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat:
                HandleTimelineKey(ref timeline, inputEvent.Key, inputEvent.Type == InputEventType.KeyRepeat);
                return true;
            case InputEventType.MouseButtonDown:
                HandleTimelinePress(ref timeline, inputEvent);
                return true;
            case InputEventType.MouseMove or InputEventType.MouseWheel:
                return true;
            default:
                return false;
        }
    }

    public static void Update(ref StepClock clock)
    {
        if (Profiler.IsEnabled && Ui.IsInitialized)
        {
            UpdatePause(ref State.Timeline, ref clock);
        }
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

        if (!State.Timeline.IsShown)
        {
            return;
        }

        Profiler.Begin("DevUi"u8);
        ShowTimeline(ref Ui.State, gameArea);
        Profiler.End();
    }
}
