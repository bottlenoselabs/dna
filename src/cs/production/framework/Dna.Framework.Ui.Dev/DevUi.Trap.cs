// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int TrapRateCount = 3;
    private const float NoticeHeight = UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);

    private static void ChangeTrap(ref DevUiState state, int direction)
    {
        state.Trap.Rate = (DevUiTrapRate)(((int)state.Trap.Rate + direction + TrapRateCount) % TrapRateCount);
        RecordIfWanted(state);
    }

    private static void RecordIfWanted(in DevUiState state)
    {
        Profiler.RecordForTimeHistory(state.View == DevUiView.TimeHistory || state.Trap.Rate != DevUiTrapRate.Off);
    }

    private static void CatchSlowFrame(ref DevUiState state, ref StepClock clock)
    {
        ref var timeHistory = ref state.TimeHistory;
        var number = Profiler.NewestFrameNumber;
        var isChecked = number == state.Trap.CheckedFrame;
        state.Trap.CheckedFrame = number;
        var isSlowedBySnapshot = number == state.MemorySnapshots.FrameNumber;
        if (isChecked || isSlowedBySnapshot || !IsTrapWaiting(state) || !IsSlow(number, GetTrapFrameRate(state.Trap.Rate)))
        {
            return;
        }

        if (state.View != DevUiView.TimeHistory)
        {
            SwitchView(ref state, DevUiView.TimeHistory);
        }

        var isPausedByTrap = !clock.IsPaused && !Multiplayer.IsClient;
        clock.IsPaused |= isPausedByTrap;
        state.Pause.IsPausedByDevUi |= isPausedByTrap;
        state.Pause.IsSwitched = false;
        timeHistory.IsFrameChosen = Multiplayer.IsClient;
        state.IsViewFocused = true;
        state.HasViewHadAKeyDown = false;
        timeHistory.FrameNumber = number;
        timeHistory.CaughtFrame = number;
    }

    private static bool IsTrapWaiting(in DevUiState state)
    {
        var isWanted = state.Trap.Rate != DevUiTrapRate.Off && !Multiplayer.IsRecordingOrReplaying;
        return isWanted && !state.Menu.IsShown && !state.Pause.IsPausedByDevUi && !IsShownFrameHeld(state.TimeHistory);
    }

    private static bool IsSlow(long frameNumber, int frameRate)
    {
        if (!Profiler.TryGetFrame(frameNumber, out var startTicks, out var endTicks))
        {
            return false;
        }

        var screenWait = Profiler.GetStageTime(frameNumber, ProfilerStage.ScreenWait);
        var screenWaitTicks = screenWait.IsTimed ? screenWait.EndTicks - screenWait.StartTicks : 0;
        return GetFrameRate(endTicks - startTicks - screenWaitTicks) < frameRate;
    }

    private static int GetTrapFrameRate(DevUiTrapRate rate)
    {
        return rate == DevUiTrapRate.BelowTarget ? TargetFrameRate : AcceptableFrameRate;
    }

    private static bool AreFramesAfterTheCaughtMissing(in DevUiTimeHistory timeHistory)
    {
        return IsCaughtFrameShown(timeHistory) && Profiler.NewestFrameNumber - timeHistory.CaughtFrame < Profiler.FramesKeptAroundTheShown;
    }

    private static bool IsCaughtFrameShown(in DevUiTimeHistory timeHistory)
    {
        return timeHistory.CaughtFrame == timeHistory.FrameNumber;
    }

    private static void AddNotice(ref UiState state, in DevUiTimeHistoryLayout layout)
    {
        if (layout.NoticeHeight == 0)
        {
            return;
        }

        var top = layout.Window.Position.Y + HeaderHeight;
        state.Text.Clear();
        _ = state.Text.AppendFormat("Profile trap: frame {0} took "u8, layout.FrameNumber);
        AppendLength(ref state, layout.EndTicks - layout.StartTicks);
        _ = state.Text.AppendFormat(", below {0} FPS."u8, GetTrapFrameRate(State.Trap.Rate));
        if (State.Pause.IsGamePaused)
        {
            _ = state.Text.Append(" The game is paused."u8);
        }

        AddRowLine(layout.Window, top + layout.NoticeHeight);
        PushRowClip(layout.Window, top, layout.NoticeHeight);
        var textTop = top + ((layout.NoticeHeight - UiTextStyles.LabelHeight) / 2);
        Ui.AddText(new Vector2(layout.Window.Position.X + UiSizes.Space2, textTop), state.Text, Ui.Colors.Error);
        Ui.PopClip();
    }
}
