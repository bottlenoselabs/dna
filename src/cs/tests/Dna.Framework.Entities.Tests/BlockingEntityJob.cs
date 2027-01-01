// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BlockingEntityJob : IEntityJob
{
    public int* IsReleased { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        unsafe
        {
            while (Volatile.Read(ref *IsReleased) == 0)
            {
                Thread.Sleep(1);
            }
        }
    }

    public void Release()
    {
        unsafe
        {
            Volatile.Write(ref *IsReleased, 1);
        }
    }
}
