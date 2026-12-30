// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BlockingJob : IJob
{
    public int* IsStarted { get; init; }

    public int* IsReleased { get; init; }

    public void Execute()
    {
        unsafe
        {
            Volatile.Write(ref *IsStarted, 1);
            while (Volatile.Read(ref *IsReleased) == 0)
            {
                Thread.Sleep(1);
            }
        }
    }
}
