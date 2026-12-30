// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal readonly struct BytesSystem : ISystem
{
    public ArrayBounded<byte> Bytes { get; init; }

    public BytesUse Use { get; init; }

    public void Run(World world)
    {
        switch (Use)
        {
            case BytesUse.Read:
                Assert.True(world.Read(Bytes.AsSpan()).IsError);
                break;
            case BytesUse.Count:
                Assert.Equal(0, world.CountBytes());
                break;
            case BytesUse.Write:
                world.Write(Bytes);
                break;
        }
    }

    public void Destroy()
    {
    }
}
