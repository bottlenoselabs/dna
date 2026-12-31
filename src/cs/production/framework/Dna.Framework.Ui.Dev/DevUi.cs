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
        state.Bar = default;
        state.Menu = default;
        state.Trap = default;
        SwitchTimeline(ref state, false);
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

        ref var state = ref State;
        if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Grave)
        {
            SwitchMenuOrTimeline(ref state);
            return true;
        }

        if (!state.Menu.IsShown && !state.Timeline.IsFocused)
        {
            return false;
        }

        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat:
                HandleKey(ref state, inputEvent.Key, inputEvent.Type == InputEventType.KeyRepeat);
                return true;
            case InputEventType.MouseButtonDown:
                HandlePress(ref state, inputEvent);
                return true;
            case InputEventType.MouseMove:
                FocusMenuRowUnder(ref state.Menu, inputEvent);
                return true;
            case InputEventType.MouseWheel:
                return true;
            default:
                return false;
        }
    }

    public static void Update(ref StepClock clock)
    {
        if (Profiler.IsEnabled && Ui.IsInitialized)
        {
            ref var state = ref State;
            CatchSlowFrame(ref state, ref clock);
            UpdatePause(ref state, ref clock);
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

        ref var state = ref State;
        Profiler.Begin("DevUi"u8);
        MeasureFrames(ref state.Bar, ref Ui.State);
        if (state.Menu.IsShown)
        {
            ShowMenu(gameArea);
        }
        else if (state.Timeline.IsShown)
        {
            ShowTimeline(ref Ui.State, gameArea);
        }
        else
        {
            ShowBar(state.Bar, gameArea);
        }

        Profiler.End();
    }

    private static void SwitchMenuOrTimeline(ref DevUiState state)
    {
        if (state.Timeline.IsShown)
        {
            SwitchTimeline(ref state, false);
            if (state.Trap.Rate != DevUiTrapRate.Off)
            {
                ShowProfileInMenu(ref state.Menu, TrapRow);
            }

            return;
        }

        SwitchMenu(ref state.Menu, !state.Menu.IsShown);
    }

    private static void HandleKey(
        ref DevUiState state,
        Key key,
        bool isRepeated)
    {
        if (state.Menu.IsShown)
        {
            if (!isRepeated)
            {
                HandleMenuKey(ref state, key);
            }

            return;
        }

        state.Timeline.HasHadAKeyDown |= !isRepeated;
        if (state.Timeline.HasHadAKeyDown)
        {
            HandleTimelineKey(ref state.Timeline, key, isRepeated);
        }
    }

    private static void HandlePress(ref DevUiState state, in InputEvent inputEvent)
    {
        if (state.Menu.IsShown)
        {
            HandleMenuPress(ref state, inputEvent);
        }
        else
        {
            HandleTimelinePress(ref state.Timeline, inputEvent);
        }
    }
}
