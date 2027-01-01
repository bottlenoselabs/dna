// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal struct RecordingSystem : ISystem
{
    private int _runs;

    public int Number { get; init; }

    public nint DestroyCount { get; init; }

    public void Run(World world)
    {
        _runs++;
        ref var record = ref world.Get<TestRecord>();
        record.Order = (record.Order * 10) + Number;
        record.Runs = _runs;
    }

    public readonly void Destroy()
    {
        if (DestroyCount != 0)
        {
            unsafe
            {
                *(int*)DestroyCount += 1;
            }
        }
    }
}
