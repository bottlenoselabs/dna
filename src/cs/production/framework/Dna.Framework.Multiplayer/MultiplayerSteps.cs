// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerSteps
{
    private ArrayBounded<MultiplayerStep> _steps;

    public readonly int Capacity => _steps.Capacity;

    public static MultiplayerSteps Create(int capacity)
    {
        var steps = ArrayBounded.Create<MultiplayerStep>(Memory.Allocator, capacity);
        for (var i = 0; i < capacity; i++)
        {
            _ = steps.Add(default);
        }

        return new MultiplayerSteps { _steps = steps };
    }

    [UnscopedRef]
    public readonly ref MultiplayerStep Get(long step)
    {
        return ref _steps[(int)(step % _steps.Capacity)];
    }

    public void Destroy()
    {
        _steps.Destroy();
        _steps = default;
    }
}
