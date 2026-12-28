// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct EntityJobBatch<TJob> : IJobBatch
    where TJob : unmanaged, IEntityJob
{
    public TJob Job { get; init; }

    public WorldState* World { get; init; }

    public int Table { get; init; }

    public EntityCommandList* Commands { get; init; }

    public int BatchSize { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var commands = Commands == null ? null : Commands + (start / BatchSize);
        var worldBefore = EntityJobCommands.World;
        var commandsBefore = EntityJobCommands.Commands;
        EntityJobCommands.Set(World, commands);
        Job.Execute(new EntityTable(World, Table), start, end);
        EntityJobCommands.Set(worldBefore, commandsBefore);
        unsafe
        {
            World->FinishBatch();
        }
    }
}
