// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class MemoryLockTests
{
    private const int CountPerThread = 20000;

    private static MemoryLock _lock;
    private static int _count;

    [Fact]
    public void WhenThreadsCountUnderALock_ThenNoCountIsLost()
    {
        _count = 0;
        var first = new System.Threading.Thread(CountUnderLock);
        var second = new System.Threading.Thread(CountUnderLock);

        first.Start();
        second.Start();
        CountUnderLock();
        first.Join();
        second.Join();

        Assert.Equal(3 * CountPerThread, _count);
    }

    private static void CountUnderLock()
    {
        for (var i = 0; i < CountPerThread; i++)
        {
            _lock.Enter();
            _count++;
            _lock.Exit();
        }
    }
}
