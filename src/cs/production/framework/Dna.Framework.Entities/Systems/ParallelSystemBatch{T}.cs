// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct ParallelSystemBatch<T> : IEntityJob
    where T : unmanaged, IParallelSystem
{
    public T System { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        var stackCheck = MemoryStackCheck.Begin();
        System.Run(new EntityBatch(table, start, end));
        stackCheck.End(SystemDescriber<T>.Functions.GetName());
    }
}
