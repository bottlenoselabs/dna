// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float LargestClickDistance = 4;
    private const float HalfAPixel = 0.5f;

    private static void HandleTimeHistoryPress(ref DevUiTimeHistory timeHistory, in InputEvent inputEvent)
    {
        Ui.NotePress(ref Ui.State, inputEvent.MouseButton, true);
        ref readonly var layout = ref State.Layout;
        if (inputEvent.MouseButton != MouseButton.Left || layout.FrameNumber != timeHistory.FrameNumber)
        {
            return;
        }

        var position = (inputEvent.MousePosition + new Vector2(HalfAPixel)) / Ui.Scale;
        if (!Ui.Contains(layout.Tracks, position) || TryPressStage(ref timeHistory, layout, position))
        {
            return;
        }

        if (TryFindBlock(layout, position, out var thread, out var index))
        {
            Select(ref timeHistory, thread, index);
        }
    }

    private static bool TryFindBlock(
        in DevUiTimeHistoryLayout layout,
        Vector2 position,
        out int thread,
        out int index)
    {
        index = 0;
        var top = position.Y - GetRowTop(layout, GameThread);
        var isOnGameThread = top < GameRowHeight;
        thread = isOnGameThread ? GameThread : (int)((top - GameRowHeight) / layout.ThreadRowHeight) + layout.FirstWorker;
        if (!IsThreadShown(layout, thread))
        {
            return false;
        }

        var lane = isOnGameThread ? Math.Clamp((int)((top - GameRowPadding) / GameLaneHeight), 0, GameLaneCount - 1) : 0;
        var smallestDistance = float.MaxValue;
        var events = Profiler.GetEvents(layout.FrameNumber, thread);
        for (var i = 0; i < events.Length; i++)
        {
            ref readonly var added = ref events[i];
            if (GetLane(thread, added) != lane || !IsInView(layout, added.StartTicks, added.EndTicks))
            {
                continue;
            }

            var block = GetBlock(
                layout,
                added.StartTicks,
                added.EndTicks,
                i);
            var distance = Math.Max(Math.Max(block.Left - position.X, position.X - block.Right), 0);
            if (distance < smallestDistance)
            {
                smallestDistance = distance;
                index = i;
            }
        }

        return smallestDistance <= LargestClickDistance;
    }
}
