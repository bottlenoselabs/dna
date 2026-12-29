// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerInputs
{
    public const int Capacity = 64;

    private MultiplayerInputItems _items;

    public long First { get; private set; }

    public int Count { get; private set; }

    public readonly long End => First + Count;

    [UnscopedRef]
    public ref MultiplayerInput this[long index] => ref _items[(int)(index % Capacity)];

    public bool TryAdd(ReadOnlySpan<byte> input)
    {
        if (Count == Capacity)
        {
            return false;
        }

        ref var added = ref this[End];
        added = default;
        input.CopyTo(added[..]);
        Count++;
        return true;
    }

    public void RemoveBefore(long index)
    {
        var removedCount = (int)Math.Clamp(index - First, 0, Count);
        First += removedCount;
        Count -= removedCount;
    }
}
