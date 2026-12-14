// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct InputQueue
{
    private InputEventBuffer _events;
    private long _readCount;
    private long _frameCount;
    private long _addedCount;
    private bool _isLosingEvents;
    private bool _isLossReported;

    public void BeginFrame(out bool isLossNew)
    {
        _frameCount = _addedCount;
        isLossNew = _isLosingEvents && !_isLossReported;
        _isLossReported |= isLossNew;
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

    public bool TryAdd(
        in InputEvent inputEvent,
        int reservedCount)
    {
        if (TryMerge(inputEvent))
        {
            return true;
        }

        var freeCount = InputEventBuffer.Length - (_addedCount - _readCount);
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

    [UnscopedRef]
    private ref InputEvent GetEvent(long number)
    {
        return ref _events[(int)(number % InputEventBuffer.Length)];
    }
}
