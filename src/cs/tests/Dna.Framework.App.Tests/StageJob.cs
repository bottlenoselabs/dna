// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct StageJob : IJobBatch
{
    public const int BatchCount = 64;

    private static int _doneCount;

    public static int DoneCount
    {
        get => Volatile.Read(ref _doneCount);
        set => Volatile.Write(ref _doneCount, value);
    }

    public void Execute(
        int start,
        int end)
    {
        _ = Interlocked.Add(ref _doneCount, end - start);
    }
}
