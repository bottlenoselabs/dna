// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputQueue
{
    public const int Capacity = 1024;

    private ArrayFixed<InputEvent> _events;
    private long _readCount;
    private long _frameCount;
    private long _frameStart;
    private long _addedCount;
    private bool _isLosingEvents;
    private bool _isLossReported;

    public readonly bool IsAlive => _events.IsAlive;

    public bool Create(MemoryAllocator allocator)
    {
        _events = ArrayFixed.Create<InputEvent>(allocator, Capacity);
        if (!_events.IsAlive)
        {
            return false;
        }

        for (var i = 0; i < Capacity; i++)
        {
            _ = _events.Add(default);
        }

        return true;
    }

    public void Destroy()
    {
        _events.Destroy();
        this = default;
    }

    public void BeginFrame(out bool isLossNew)
    {
        _frameStart = _frameCount;
        _frameCount = _addedCount;
        isLossNew = _isLosingEvents && !_isLossReported;
        _isLossReported |= isLossNew;
    }

    public readonly void Record(ref InputRecording recording)
    {
        for (var number = _frameStart; number < _frameCount; number++)
        {
            recording.WriteEvent(GetEvent(number));
        }
    }

    public bool TryTake(out InputEvent inputEvent)
    {
        if (_readCount == _frameCount)
        {
            inputEvent = default;
            _isLosingEvents = false;
            _isLossReported = false;
            return false;
        }

        inputEvent = GetEvent(_readCount);
        _readCount++;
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

        var freeCount = Capacity - (_addedCount - _readCount);
        if (freeCount <= reservedCount)
        {
            _isLosingEvents = true;
            return false;
        }

        GetEvent(_addedCount) = inputEvent;
        _addedCount++;
        return true;
    }

    private bool TryMerge(in InputEvent inputEvent)
    {
        if (_addedCount == _frameCount || inputEvent.Type is not (InputEventType.MouseMove or InputEventType.MouseWheel))
        {
            return false;
        }

        ref var last = ref GetEvent(_addedCount - 1);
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

    private readonly ref InputEvent GetEvent(long number)
    {
        return ref _events[(int)(number % Capacity)];
    }
}
