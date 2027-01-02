// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputQueue
{
    public const int Capacity = 1024;

    private MemoryAllocator _allocator;
    private MemoryBlock _block;
    private int _lostCount;

    public readonly bool IsAlive => !_block.IsEmpty && _allocator.IsAlive;

    private readonly ref ArrayBoundedInline<InputEvent, InputEvents> Events => ref _block.AsSpan<ArrayBoundedInline<InputEvent, InputEvents>>()[0];

    public bool Create(MemoryAllocator allocator)
    {
        _allocator = allocator;
        _block = allocator.Allocate<ArrayBoundedInline<InputEvent, InputEvents>>(1);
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

    public ArrayFrozen<InputEvent> TakeAll(MemoryStack stack, out int lostCount)
    {
        lostCount = _lostCount;
        _lostCount = 0;
        if (!IsAlive)
        {
            return stack.CreateArrayFrozen<InputEvent>(0);
        }

        var events = stack.CreateArrayFrozen<InputEvent>(Events.Count);
        if (events.IsAlive)
        {
            Events.AsSpan().CopyTo(events.AsSpan());
        }

        Events.Clear();
        return events;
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
            _lostCount++;
            return false;
        }

        return Events.Add(inputEvent);
    }

    private readonly bool TryMerge(in InputEvent inputEvent)
    {
        if (Events.IsEmpty || inputEvent.Type is not (InputEventType.MouseMove or InputEventType.MouseWheel))
        {
            return false;
        }

        ref var last = ref Events[Events.Count - 1];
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
