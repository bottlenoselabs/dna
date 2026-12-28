// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct LeavingSystem : ISystem
{
    public void Run(World world)
    {
        _ = Memory.LocalStack.CreateArrayBounded<int>(1);
    }

    public void Destroy()
    {
    }
}
