// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct EntityJobBatch<TJob> : IJobBatch
    where TJob : unmanaged, IEntityJob
{
    public TJob Job { get; init; }

    public WorldState* World { get; init; }

    public int Table { get; init; }

    public void Execute(
        int start,
        int end)
    {
        Job.Execute(new EntityTable(World, Table), start, end);
        unsafe
        {
            World->FinishBatch();
        }
    }
}
