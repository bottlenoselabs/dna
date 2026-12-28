// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal readonly unsafe struct MeetingParallelSystem : IParallelSystem
{
    public const int BatchCount = 2;

    private const long MillisecondsToWait = 5000;

    public int* ArrivedCount { get; init; }

    public ulong* ThreadIds { get; init; }

    public bool LeavesItsArray { get; init; }

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ThreadIds[start == 0 ? 0 : 1] = Thread.CurrentId;
        var positions = table.GetSpan<TestPosition>()[start..end];
        var items = Memory.LocalStack.CreateArrayBounded<int>(end - start);
        MeetTheOther();
        for (var row = start; row < end; row++)
        {
            _ = items.Add(row);
        }

        MeetTheOther();
        for (var i = 0; i < positions.Length; i++)
        {
            positions[i].X = items[i];
        }

        if (!LeavesItsArray)
        {
            items.Destroy();
        }
    }

    private void MeetTheOther()
    {
        var arrived = Interlocked.Increment(ref *ArrivedCount);
        var awaited = (arrived + 1) / BatchCount * BatchCount;
        var giveUpAt = Environment.TickCount64 + MillisecondsToWait;
        while (Volatile.Read(ref *ArrivedCount) < awaited && Environment.TickCount64 < giveUpAt)
        {
            System.Threading.Thread.Sleep(1);
        }
    }
}
