// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputQueue
{
    public const int Capacity = 1024;

    private QueueFixed<InputEvent> _events;
    private int _takeableCount;
    private int _newCount;
    private bool _isLosingEvents;
    private bool _isLossReported;

    public readonly bool IsAlive => _events.IsAlive;

    public bool Create(MemoryAllocator allocator)
    {
        _events = QueueFixed.Create<InputEvent>(allocator, Capacity);
        return _events.IsAlive;
    }

    public void Destroy()
    {
        _events.Destroy();
        this = default;
    }

    public void BeginFrame(out bool isLossNew)
    {
        if (!IsAlive)
        {
            isLossNew = false;
            return;
        }

        _newCount = _events.Count - _takeableCount;
        _takeableCount = _events.Count;
        isLossNew = _isLosingEvents && !_isLossReported;
        _isLossReported |= isLossNew;
    }

    public readonly void Record(ref InputRecording recording)
    {
        for (var index = _takeableCount - _newCount; index < _takeableCount; index++)
        {
            recording.WriteEvent(_events[index]);
        }
    }

    public bool TryTake(out InputEvent inputEvent)
    {
        if (_takeableCount == 0)
        {
            inputEvent = default;
            _isLosingEvents = false;
            _isLossReported = false;
            return false;
        }

        inputEvent = _events.Dequeue();
        _takeableCount--;
        _newCount = Math.Min(_newCount, _takeableCount);
        return true;
    }

    public bool TryAdd(in InputEvent inputEvent, int reservedCount)
    {
        if (!IsAlive)
        {
            Checks.Fail("An input event came before the input was initialized, or after it was shut down."u8);
            return false;
        }

        if (TryMerge(inputEvent))
        {
            return true;
        }

        var freeCount = Capacity - _events.Count;
        if (freeCount <= reservedCount)
        {
            _isLosingEvents = true;
            return false;
        }

        return _events.Enqueue(inputEvent);
    }

    private readonly bool TryMerge(in InputEvent inputEvent)
    {
        if (_events.Count == _takeableCount || inputEvent.Type is not (InputEventType.MouseMove or InputEventType.MouseWheel))
        {
            return false;
        }

        ref var last = ref _events.PeekBack();
        if (last.Type != inputEvent.Type)
        {
            return false;
        }

        last = inputEvent with
        {
            MouseMovement = last.MouseMovement + inputEvent.MouseMovement,
            MouseWheel = last.MouseWheel + inputEvent.MouseWheel
        };
        return true;
    }
}
