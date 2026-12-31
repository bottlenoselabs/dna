// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ThreadTests
{
    private static ulong _startedThreadId;
    private static bool _isStartedThreadMain;
    private static int _startedPriority;
    private static bool _isStartedThrottled;
    private static int _isReleased;
    private static int _runCount;

    [Fact]
    public void WhenAThreadIsStarted_ThenItsFunctionRunsOnAThreadOfItsOwn()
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
    public void WhenTwoThreadsAreStarted_ThenTheyHaveIdsOfTheirOwn()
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
    public void GivenAStackThatIsReusedAtOnce_WhenManyThreadsAreStarted_ThenEachRunsItsFunctionOnce()
    {
        const int ThreadCount = 200;
        _runCount = 0;

        for (var i = 0; i < ThreadCount; i++)
        {
            var thread = Thread.Start(&CountRun, ThreadWork.Frame).Value;
            OverwriteStack();
            thread.Join();
        }

        Assert.Equal(ThreadCount, _runCount);
    }

    [Fact]
    public void WhenAThreadIsStartedForAFramesWork_ThenItRunsAtTheGamesPriority()
    {
        _startedPriority = int.MinValue;

        var thread = Thread.Start(&RecordPriority, ThreadWork.Frame);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.Equal(ThreadPriorities.GetFrame(), _startedPriority);
    }

    [Fact]
    public void WhenAThreadIsStartedForBackgroundWork_ThenItRunsAtALowPriority()
    {
        if (TargetPlatform.IsWindows)
        {
            Assert.Skip("Windows runs a thread with a lower priority only when no core has anything else to run, so it throttles background work instead.");
            return;
        }

        _startedPriority = int.MinValue;
        var priorityBefore = ThreadPriorities.GetCurrent();
        var thread = Thread.Start(&RecordPriority, ThreadWork.Background);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.Equal(ThreadPriorities.Background, _startedPriority);
        Assert.Equal(priorityBefore, ThreadPriorities.GetCurrent());
    }

    [Fact]
    public void GivenWindows_WhenAThreadIsStartedForBackgroundWork_ThenItIsThrottledAtItsStartersPriority()
    {
        if (!TargetPlatform.IsWindows)
        {
            Assert.Skip("Power throttling is Windows's.");
            return;
        }

        _startedPriority = int.MinValue;
        _isStartedThrottled = false;
        var priorityBefore = ThreadPriorities.GetCurrent();
        var thread = Thread.Start(&RecordPriority, ThreadWork.Background);

        Assert.False(thread.IsError);
        thread.Value.Join();
        Assert.Equal(priorityBefore, _startedPriority);
        Assert.True(_isStartedThrottled);
        Assert.Equal(priorityBefore, ThreadPriorities.GetCurrent());
        Assert.False(WindowsThreadThrottling.IsCurrentThrottled());
    }

    [Fact]
    public void GivenCoresThatAreAllBusy_WhenAThreadIsStartedForBackgroundWork_ThenItStillRuns()
    {
        _isReleased = 0;
        var busyThreads = new Thread[Environment.ProcessorCount];
        for (var i = 0; i < busyThreads.Length; i++)
        {
            busyThreads[i] = Thread.Start(&SpinUntilReleased, ThreadWork.Frame).Value;
        }

        var start = Stopwatch.GetTimestamp();
        var thread = Thread.Start(&RecordPriority, ThreadWork.Background).Value;
        thread.Join();
        var elapsed = Stopwatch.GetElapsedTime(start);
        Volatile.Write(ref _isReleased, 1);
        foreach (var busyThread in busyThreads)
        {
            busyThread.Join();
        }

        Assert.InRange(elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void GivenLinux_WhenAThreadsIdIsRead_ThenItIsTheOneLinuxGives()
    {
        if (!TargetPlatform.IsLinux)
        {
            Assert.Skip("/proc/thread-self is Linux's.");
            return;
        }

        Assert.Equal(LinuxThreadIds.GetCurrent(), Thread.CurrentId);
    }

    [Fact]
    public void WhenAThreadSleeps_ThenItWaitsAtLeastThatLong()
    {
        var start = Stopwatch.GetTimestamp();

        Thread.Sleep(20);

        Assert.True(Stopwatch.GetElapsedTime(start).TotalMilliseconds >= 19);
    }

    [Fact]
    public void WhenAThreadBacksOff_ThenItSpinsAndThenSleeps()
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

    private static void CountRun()
    {
        _ = Interlocked.Increment(ref _runCount);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void OverwriteStack()
    {
        Span<byte> stack = stackalloc byte[1024];
        stack.Fill(byte.MaxValue);
    }

    private static void RecordThread()
    {
        _startedThreadId = Thread.CurrentId;
        _isStartedThreadMain = (TargetPlatform.IsMacOS || TargetPlatform.IsLinux) && Thread.IsMain;
    }

    private static void RecordPriority()
    {
        _startedPriority = ThreadPriorities.GetCurrent();
        _isStartedThrottled = TargetPlatform.IsWindows && WindowsThreadThrottling.IsCurrentThrottled();
    }

    private static void SpinUntilReleased()
    {
        while (Volatile.Read(ref _isReleased) == 0)
        {
        }
    }

    private static void WaitForRelease()
    {
        var backOff = default(ThreadBackOff);
        while (Volatile.Read(ref _isReleased) == 0)
        {
            backOff.Wait();
        }
    }
}
