// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct HotReloadQueue
{
    public const int Capacity = 8;

    private ArrayFrozen<HotReloadQueuedEvent> _events;
    private long _pushedCount;
    private long _takenCount;

    public readonly bool IsAlive => _events.IsAlive;

    public void Create()
    {
        _events = ArrayFrozen.Create<HotReloadQueuedEvent>(Memory.Allocator, Capacity);
        foreach (ref var queuedEvent in _events.AsSpan())
        {
            queuedEvent.Path = StringBounded.Create(Memory.Allocator, Files.MaximumPathLength);
        }
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        foreach (ref var queuedEvent in _events.AsSpan())
        {
            queuedEvent.Path.Destroy();
        }

        _events.Destroy();
        this = default;
    }

    public void Push(in HotReloadEvent reloadEvent)
    {
        ref var queuedEvent = ref _events[(int)(_pushedCount % Capacity)];
        queuedEvent.Type = reloadEvent.Type;
        queuedEvent.Path.Clear();
        _ = queuedEvent.Path.Append(reloadEvent.Path);
        _pushedCount++;
        _takenCount = Math.Max(_takenCount, _pushedCount - Capacity);
    }

    [UnscopedRef]
    public bool TryTake(out HotReloadEvent reloadEvent)
    {
        if (_takenCount == _pushedCount)
        {
            reloadEvent = default;
            return false;
        }

        ref var queuedEvent = ref _events[(int)(_takenCount % Capacity)];
        _takenCount++;
        reloadEvent = new HotReloadEvent(queuedEvent.Type, queuedEvent.Path);
        return true;
    }
}
