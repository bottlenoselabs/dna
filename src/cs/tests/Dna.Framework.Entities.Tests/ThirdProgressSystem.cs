// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct ThirdProgressSystem : ISystem
{
    public static int ProgressesPerRun => 3;

    public void Run(World world)
    {
        world.Get<TestRecord>().Runs++;
    }

    public void Destroy()
    {
    }
}
