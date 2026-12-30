// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct WorldCopy
{
    private WorldCopy(ArrayDynamic<byte> bytes)
    {
        Bytes = bytes;
    }

    public bool IsAlive => Bytes.IsAlive;

    internal ArrayDynamic<byte> Bytes { get; }

    public static WorldCopy Create(MemoryAllocator allocator, MemoryCallSite callSite = default)
    {
        return new WorldCopy(ArrayDynamic.Create<byte>(allocator, callSite));
    }

    public bool IsOf(World world)
    {
        return IsAlive && world.IsAlive && world.IsIn(this);
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            Bytes.Destroy();
        }
    }
}
