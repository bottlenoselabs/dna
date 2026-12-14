// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct InputButtons
{
    private UInt128 _down;
    private UInt128 _pressed;
    private UInt128 _released;

    public readonly bool IsDown(int index)
    {
        return Contains(_down, index);
    }

    public readonly bool WasPressed(int index)
    {
        return Contains(_pressed, index);
    }

    public readonly bool WasReleased(int index)
    {
        return Contains(_released, index);
    }

    public void Set(int index, bool isDown)
    {
        if (index == 0 || IsDown(index) == isDown)
        {
            return;
        }

        var bit = GetBit(index);
        if (isDown)
        {
            _down |= bit;
            _pressed |= bit;
        }
        else
        {
            _down &= ~bit;
            _released |= bit;
        }
    }

    public void ReleaseAll()
    {
        _released |= _down;
        _down = 0;
    }

    public void BeginFrame()
    {
        _pressed = 0;
        _released = 0;
    }

    private static bool Contains(UInt128 buttons, int index)
    {
        return (buttons & GetBit(index)) != 0;
    }

    private static UInt128 GetBit(int index)
    {
        return UInt128.One << index;
    }
}
