// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed unsafe class ThreadsTests
{
    private const int CountPerThread = 20000;

    private static ulong _startedThreadId;
    private static bool _isStartedThreadMain;
    private static MemoryLock _lock;
    private static int _count;

    [Fact]
    public void AFunctionRunsOnAThreadOfItsOwn()
    {
        _startedThreadId = 0;
        var thread = Threads.Start(&RecordThread);

        Assert.False(thread.IsError);
        Threads.Join(thread.Value);
        Assert.NotEqual(0UL, _startedThreadId);
        Assert.NotEqual(Threads.CurrentId, _startedThreadId);
        Assert.Equal(Threads.CurrentId, Threads.CurrentId);
        Assert.False(_isStartedThreadMain);
    }

    [Fact]
    public void SleepingWaitsAtLeastThatLong()
    {
        var start = Stopwatch.GetTimestamp();

        Threads.Sleep(20);

        Assert.True(Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 19);
    }

    [Fact]
    public void ALockKeepsThreadsApart()
    {
        _count = 0;
        var first = Threads.Start(&CountUnderLock);
        var second = Threads.Start(&CountUnderLock);

        CountUnderLock();
        Threads.Join(first.Value);
        Threads.Join(second.Value);

        Assert.Equal(3 * CountPerThread, _count);
    }

    [Fact]
    public void BackingOffEndsInShortSleeps()
    {
        var backOff = default(ThreadBackOff);
        var start = Stopwatch.GetTimestamp();

        for (var i = 0; i < 40; i++)
        {
            backOff.Wait();
        }

        Assert.True(Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 9);
    }

    private static void RecordThread()
    {
        _startedThreadId = Threads.CurrentId;
        _isStartedThreadMain = (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()) && Threads.IsMain;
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
