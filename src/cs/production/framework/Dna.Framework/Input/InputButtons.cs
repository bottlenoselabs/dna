// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputButtons
{
    public const int Count = 128;

    private const int BitsPerWord = 64;

    private ulong _heldLow;
    private ulong _heldHigh;

    public readonly int HeldCount => CountBits(_heldLow) + CountBits(_heldHigh);

    public readonly bool IsHeld(int index)
    {
        var word = index < BitsPerWord ? _heldLow : _heldHigh;
        return (word & GetBit(index)) != 0;
    }

    public void Hold(int index)
    {
        if (index < BitsPerWord)
        {
            _heldLow |= GetBit(index);
        }
        else
        {
            _heldHigh |= GetBit(index);
        }
    }

    public void Release(int index)
    {
        if (index < BitsPerWord)
        {
            _heldLow &= ~GetBit(index);
        }
        else
        {
            _heldHigh &= ~GetBit(index);
        }
    }

    private static ulong GetBit(int index)
    {
        return 1UL << (index % BitsPerWord);
    }

    private static int CountBits(ulong bits)
    {
        var count = 0;
        while (bits != 0)
        {
            bits &= bits - 1;
            count++;
        }

        return count;
    }
}
