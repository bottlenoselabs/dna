// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputQueue
{
    public const int Capacity = 1024;

    private MemoryAllocator _allocator;
    private MemoryBlock _block;
    private int _takeableCount;
    private int _newCount;
    private bool _isLosingEvents;
    private bool _isLossReported;

    public readonly bool IsAlive => !_block.IsEmpty && _allocator.IsAlive;

    private readonly ref QueueBoundedInline<InputEvent, InputEvents> Events => ref _block.AsSpan<QueueBoundedInline<InputEvent, InputEvents>>()[0];

    public bool Create(MemoryAllocator allocator)
    {
        _allocator = allocator;
        _block = allocator.Allocate<QueueBoundedInline<InputEvent, InputEvents>>(1);
        if (_block.IsEmpty)
        {
            return false;
        }

        Events.Clear();
        return true;
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            _allocator.Free(_block);
        }

        this = default;
    }

    public void BeginFrame(out bool isLossNew)
    {
        if (!IsAlive)
        {
            isLossNew = false;
            return;
        }

        _newCount = Events.Count - _takeableCount;
        _takeableCount = Events.Count;
        isLossNew = _isLosingEvents && !_isLossReported;
        _isLossReported |= isLossNew;
    }

    public readonly void Record(ref InputRecording recording)
    {
        for (var index = _takeableCount - _newCount; index < _takeableCount; index++)
        {
            recording.WriteEvent(Events[index]);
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

        inputEvent = Events.Dequeue();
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

        var freeCount = Capacity - Events.Count;
        if (freeCount <= reservedCount)
        {
            _isLosingEvents = true;
            return false;
        }

        return Events.Enqueue(inputEvent);
    }

    private readonly bool TryMerge(in InputEvent inputEvent)
    {
        if (Events.Count == _takeableCount || inputEvent.Type is not (InputEventType.MouseMove or InputEventType.MouseWheel))
        {
            return false;
        }

        ref var last = ref Events.PeekBack();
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
