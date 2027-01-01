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
        state.ShownUiFrame = 0;
        state.IsLastKeyTaken = false;
        state.Gamepad = default;
        state.Menu = default;
        state.Pause = default;
        state.Trap = default;
        SwitchView(ref state, DevUiView.None);
        state.MemorySamples.Items.Destroy();
        state.MemorySamples = default;
        state.MemorySnapshots = default;
        state.Kinds.Numbers.Destroy();
        state.Kinds = default;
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
        state.ShownUiFrame = Ui.State.FrameCount;
        RepeatGamepadKey(ref state);
        Profiler.Begin("DevUi"u8);
        MeasureFrames(ref state.Bar, ref Ui.State);
        SampleMemory(ref state.MemorySamples, Ui.State.Time);
        var layerOptions = new UiLayerOptions { Level = UiLayerLevel.Developer };
        Ui.BeginLayer(GetLayerId(), layerOptions);
        if (state.Menu.IsShown)
        {
            ShowMenu(gameArea);
        }
        else if (state.View == DevUiView.TimeHistory)
        {
            ShowTimeHistory(ref Ui.State, gameArea);
        }
        else if (state.View == DevUiView.MemoryBudgets)
        {
            ShowMemoryBudgets(ref Ui.State, gameArea);
        }
        else if (state.View == DevUiView.MemoryHistory)
        {
            ShowMemoryHistory(ref Ui.State, gameArea);
        }
        else if (!state.Bar.IsHidden)
        {
            ShowBar(state.Bar, gameArea);
        }

        var screen = new UiRectangle { Size = Ui.Size };
        Ui.EndLayer(HasInput(state) ? screen : default);
        Profiler.End();
    }

    internal static int TakeEvents(Span<InputEvent> events)
    {
        if (!Profiler.IsEnabled || !Ui.IsInitialized)
        {
            return events.Length;
        }

        var shownUiFrame = State.ShownUiFrame;
        if (shownUiFrame == 0 || shownUiFrame != Ui.State.FrameCount)
        {
            State.Gamepad = default;
            return events.Length;
        }

        var leftCount = 0;
        foreach (ref readonly var inputEvent in events)
        {
            if (!HandleEvent(inputEvent))
            {
                events[leftCount] = inputEvent;
                leftCount++;
            }
        }

        return leftCount;
    }

    internal static bool HandleEvent(in InputEvent inputEvent)
    {
        ref var state = ref State;
        Ui.NoteDevice(ref Ui.State, inputEvent);
        var hadInput = HasInput(state);
        var isTaken = TryTakeEvent(ref state, inputEvent, hadInput);
        if (hadInput && !HasInput(state))
        {
            Ui.HideLayer(GetLayerId(), UiLayerLevel.Developer);
        }

        return isTaken;
    }

    internal static void Update(ref StepClock clock)
    {
        if (Profiler.IsEnabled && Ui.IsInitialized)
        {
            ref var state = ref State;
            CatchSlowFrame(ref state, ref clock);
            UpdatePause(ref state, ref clock);
        }
    }

    private static bool TryTakeEvent(
        ref DevUiState state,
        in InputEvent inputEvent,
        bool hasInput)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat:
                state.IsLastKeyTaken = TryTakeKey(ref state, inputEvent, hasInput);
                return state.IsLastKeyTaken;
            case InputEventType.Text or InputEventType.TextCommand:
                return state.IsLastKeyTaken;
            case InputEventType.MouseButtonDown when hasInput:
                HandlePress(ref state, inputEvent);
                return true;
            case InputEventType.MouseMove:
                var focusedRow = state.Menu.FocusedRow;
                _ = FocusMenuRowUnder(ref state.Menu, inputEvent);
                if (state.Menu.FocusedRow != focusedRow)
                {
                    state.MemorySnapshots.Notice = DevUiMemorySnapshotNotice.None;
                }

                return false;
            case InputEventType.GamepadButtonDown:
                return PressGamepadButton(ref state, inputEvent, hasInput);
            case InputEventType.GamepadButtonUp:
                LetGoOfGamepadButton(ref state, inputEvent);
                return false;
            case InputEventType.GamepadStickMove:
                return MoveStick(ref state, inputEvent, hasInput);
            default:
                return false;
        }
    }

    private static bool TryTakeKey(
        ref DevUiState state,
        in InputEvent inputEvent,
        bool hasInput)
    {
        var isRepeated = inputEvent.Type == InputEventType.KeyRepeat;
        var isOpenOrClose = inputEvent.Key == Key.Grave && !isRepeated;
        if (isOpenOrClose && (hasInput || !Ui.IsTyping(ref Ui.State)))
        {
            SwitchMenuOrView(ref state);
            return true;
        }

        if (hasInput)
        {
            HandleKey(ref state, inputEvent.Key, isRepeated);
        }

        return hasInput || (isRepeated && state.IsLastKeyTaken);
    }

    private static uint GetLayerId()
    {
        return Ui.GetId("DevUi"u8);
    }

    private static bool HasInput(in DevUiState state)
    {
        return state.Menu.IsShown || state.IsViewFocused;
    }

    private static void SwitchMenuOrView(ref DevUiState state)
    {
        if (state.View != DevUiView.None)
        {
            var isTrapRowWanted = state.View == DevUiView.TimeHistory && state.Trap.Rate != DevUiTrapRate.Off;
            SwitchView(ref state, DevUiView.None);
            if (isTrapRowWanted)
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
        if (!isRepeated)
        {
            state.MemorySnapshots.Notice = DevUiMemorySnapshotNotice.None;
        }

        if (key == Key.P && !isRepeated)
        {
            state.Pause.IsSwitched = !state.Pause.IsSwitched;
        }

        if (state.Menu.IsShown)
        {
            if (!isRepeated)
            {
                HandleMenuKey(ref state, key);
            }

            return;
        }

        HandleViewKey(ref state, key, isRepeated);
    }

    private static void HandlePress(ref DevUiState state, in InputEvent inputEvent)
    {
        state.MemorySnapshots.Notice = DevUiMemorySnapshotNotice.None;
        if (state.Menu.IsShown)
        {
            HandleMenuPress(ref state, inputEvent);
        }
        else if (state.View == DevUiView.TimeHistory)
        {
            HandleTimeHistoryPress(ref state.TimeHistory, inputEvent);
        }
        else if (state.View == DevUiView.MemoryBudgets)
        {
            HandleMemoryBudgetsPress(ref state.MemoryBudgets, inputEvent);
        }
        else
        {
            HandleMemoryHistoryPress(ref state, inputEvent);
        }
    }
}
