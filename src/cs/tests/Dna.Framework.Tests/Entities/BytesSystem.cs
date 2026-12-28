// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal readonly struct BytesSystem : ISystem
{
    public ArrayDynamic<byte> Bytes { get; init; }

    public bool IsWriting { get; init; }

    public void Run(World world)
    {
        if (IsWriting)
        {
            world.Write(Bytes);
        }
        else
        {
            Assert.True(world.Read(Bytes).IsError);
        }
    }

    public void Destroy()
    {
    }
}
