// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputButtons
{
    public const int Count = 128;

    private UInt128 _down;

    public readonly bool IsDown(int index)
    {
        return (_down & GetBit(index)) != 0;
    }

    public bool TrySet(int index, bool isDown)
    {
        if (index == 0 || IsDown(index) == isDown)
        {
            return false;
        }

        _down ^= GetBit(index);
        return true;
    }

    private static UInt128 GetBit(int index)
    {
        return UInt128.One << index;
    }
}
