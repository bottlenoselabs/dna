// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed unsafe class ThreadTests
{
    private const int CountPerThread = 20000;

    private static ulong _startedThreadId;
    private static bool _isStartedThreadMain;
    private static int _startedPriority;
    private static MemoryLock _lock;
    private static int _count;
    private static int _isReleased;

    [Fact]
    public void AFunctionRunsOnAThreadOfItsOwn()
    {
        _startedThreadId = 0;
        var thread = Thread.Start(&RecordThread, ThreadWork.Frame);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.NotEqual(0UL, _startedThreadId);
        Assert.Equal(_startedThreadId, thread.Value.Id);
        Assert.NotEqual(Thread.CurrentId, _startedThreadId);
        Assert.Equal(Thread.CurrentId, Thread.CurrentId);
        Assert.False(_isStartedThreadMain);
    }

    [Fact]
    public void ThreadsHaveIdsOfTheirOwn()
    {
        _isReleased = 0;
        var first = Thread.Start(&WaitForRelease, ThreadWork.Frame).Value;
        var second = Thread.Start(&WaitForRelease, ThreadWork.Frame).Value;
        Volatile.Write(ref _isReleased, 1);
        first.Join();
        second.Join();

        Assert.NotEqual(0UL, first.Id);
        Assert.NotEqual(0UL, second.Id);
        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(Thread.CurrentId, first.Id);
    }

    [Fact]
    public void AThreadForAFramesWorkRunsAtTheGamesPriority()
    {
        _startedPriority = int.MinValue;
        var thread = Thread.Start(&RecordPriority, ThreadWork.Frame);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.Equal(ThreadPriorities.GetFrame(), _startedPriority);
    }

    [Fact]
    public void AThreadForBackgroundWorkRunsAtALowPriority()
    {
        _startedPriority = int.MinValue;
        var priorityBefore = ThreadPriorities.GetCurrent();
        var thread = Thread.Start(&RecordPriority, ThreadWork.Background);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.Equal(ThreadPriorities.Background, _startedPriority);
        Assert.Equal(priorityBefore, ThreadPriorities.GetCurrent());
    }

    [Fact]
    public void OnLinuxTheIdIsTheOneGettidGives()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Skip("gettid is Linux's.");
            return;
        }

        Assert.Equal((ulong)LinuxThreadIds.GetCurrent(), Thread.CurrentId);
    }

    [Fact]
    public void SleepingWaitsAtLeastThatLong()
    {
        var start = Stopwatch.GetTimestamp();

        Thread.Sleep(20);

        Assert.True(Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 19);
    }

    [Fact]
    public void ALockKeepsThreadsApart()
    {
        _count = 0;
        var first = Thread.Start(&CountUnderLock, ThreadWork.Frame);
        var second = Thread.Start(&CountUnderLock, ThreadWork.Frame);

        CountUnderLock();
        first.Value.Join();
        second.Value.Join();

        Assert.Equal(3 * CountPerThread, _count);
    }

    [Fact]
    public void BackingOffSpinsThenSleeps()
    {
        var backOff = default(ThreadBackOff);
        var spinCount = 0;
        while (backOff.IsSpinning())
        {
            spinCount++;
        }

        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < 10; i++)
        {
            backOff.Wait();
        }

        Assert.True(spinCount > 0);
        Assert.True(Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 9);
    }

    private static void RecordThread()
    {
        _startedThreadId = Thread.CurrentId;
        _isStartedThreadMain = (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()) && Thread.IsMain;
    }

    private static void RecordPriority()
    {
        _startedPriority = ThreadPriorities.GetCurrent();
    }

    private static void WaitForRelease()
    {
        var backOff = default(ThreadBackOff);
        while (Volatile.Read(ref _isReleased) == 0)
        {
            backOff.Wait();
        }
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
