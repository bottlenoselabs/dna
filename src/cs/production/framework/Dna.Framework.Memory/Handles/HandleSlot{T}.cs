// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct HandleSlot<T>
    where T : unmanaged
{
    public uint Generation;
    public uint NextFreeSlot;
    public T State;

    public static bool IsTaken(uint generation)
    {
        return (generation & 1) != 0;
    }
}
