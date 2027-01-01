// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct LastEvents
{
    private const float RowHeight = 20;

    private QueueBoundedInline<InputEvent, LastEventItems> _events;

    public void Add(in InputEvent inputEvent)
    {
        ref var events = ref _events;
        for (var i = events.Count - 1; i >= 0 && IsMove(events[i]); i--)
        {
            if (IsSameMove(events[i], inputEvent))
            {
                events[i] = inputEvent;
                return;
            }
        }

        if (events.IsFull)
        {
            _ = events.Dequeue();
        }

        _ = events.Enqueue(inputEvent);
    }

    public readonly void Draw(Vector2 position, MemoryAllocatorLinearCpu memory)
    {
        for (var i = 0; i < _events.Count; i++)
        {
            var isNewest = i == _events.Count - 1;
            var rowPosition = position + new Vector2(0, i * RowHeight);
            Ui.AddText(
                rowPosition,
                EventText.Create(_events[i], memory),
                UiTextStyle.Value,
                isNewest ? Ui.Colors.Text : Ui.Colors.TextMuted);
        }
    }

    private static bool IsMove(in InputEvent inputEvent)
    {
        return inputEvent.Type is InputEventType.MouseMove or InputEventType.MouseWheel or InputEventType.GamepadStickMove;
    }

    private static bool IsSameMove(in InputEvent first, in InputEvent second)
    {
        return first.Type == second.Type && first.Gamepad == second.Gamepad && first.GamepadStick == second.GamepadStick;
    }
}
