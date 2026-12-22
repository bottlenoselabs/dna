// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct TogglingParallelSystem : IParallelSystem
{
    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        foreach (var entity in table.GetEntities()[start..end])
        {
            _ = entity.Has<TestSleeping>() ? entity.Remove<TestSleeping>() : entity.Add<TestSleeping>();
        }
    }
}
