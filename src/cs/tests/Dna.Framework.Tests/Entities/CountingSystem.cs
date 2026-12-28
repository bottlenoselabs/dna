// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct CountingSystem : ISystem
{
    private int _count;

    public CountingSystem(int count)
    {
        _count = count;
    }

    public void Run(World world)
    {
        _count++;
    }

    public readonly void Destroy()
    {
    }
}
