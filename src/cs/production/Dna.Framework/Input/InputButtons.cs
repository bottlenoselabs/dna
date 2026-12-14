// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputButtons
{
    public const int Count = 128;

    private UInt128 _held;

    public readonly int HeldCount => (int)UInt128.PopCount(_held);

    public readonly bool IsHeld(int index)
    {
        return (_held & GetBit(index)) != 0;
    }

    public void Hold(int index)
    {
        _held |= GetBit(index);
    }

    public void Release(int index)
    {
        _held &= ~GetBit(index);
    }

    private static UInt128 GetBit(int index)
    {
        return UInt128.One << index;
    }
}
