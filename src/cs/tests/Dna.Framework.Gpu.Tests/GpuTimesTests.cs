// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class GpuTimesTests : IDisposable
{
    private const int Size = 256;
    private const int MaximumAttemptCount = 10_000;

    private static readonly long ClockDifferenceTicks = Stopwatch.Frequency / 1000;

    private GpuCommandPool _pool;
    private GpuCommandPool _otherPool;
    private GpuTimeline _finished;
    private GpuTexture _target;

    public GpuTimesTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        if (Gpu.IsInitialized)
        {
            GpuTimes.Clear();
        }

        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTimedCommandsFinish_ThenTheirTimeIsBetweenTheirSubmissionAndNow()
    {
        InitializeOrSkip();
        var before = Stopwatch.GetTimestamp();

        Submit(1, true);
        var time = Take(1);

        var after = Stopwatch.GetTimestamp();
        Assert.Equal(1UL, time.CompletionValue);
        Assert.InRange(time.StartTicks, before - ClockDifferenceTicks, after);
        Assert.InRange(time.EndTicks, time.StartTicks + 1, after + ClockDifferenceTicks);
    }

    [Fact]
    public void GivenCommandsThatAreNotTimed_WhenTheyFinish_ThenOnlyTheTimedOnesHaveATime()
    {
        InitializeOrSkip();

        Submit(1, false);
        Submit(2, true);

        Assert.Equal(2UL, Take(2).CompletionValue);
        Assert.False(GpuTimes.TryTake(2, out _));
    }

    [Fact]
    public void GivenTimesThatNobodyTook_WhenMoreAreSubmitted_ThenTheOldestAreKeptInOrder()
    {
        InitializeOrSkip();

        for (var value = 1UL; value <= GpuTimeSlots.Length + 2; value++)
        {
            Submit(value, true);
            _ = GpuTimes.TryTake(0, out _);
        }

        for (var value = 1UL; value <= GpuTimeSlots.Length; value++)
        {
            Assert.Equal(value, Take(ulong.MaxValue).CompletionValue);
        }

        Assert.False(GpuTimes.TryTake(ulong.MaxValue, out _));
        Submit(100, true);
        Assert.Equal(100UL, Take(100).CompletionValue);
    }

    [Fact]
    public void WhenCommandsAreNotCompletedYet_ThenTheirTimeIsNotTaken()
    {
        InitializeOrSkip();

        Submit(5, true);

        Assert.False(GpuTimes.TryTake(4, out _));
        Assert.Equal(5UL, Take(5).CompletionValue);
    }

    [Fact]
    public void GivenTwoPoolsInFlight_WhenTheyAreUsedInTurns_ThenEachSubmissionHasItsOwnTime()
    {
        InitializeOrSkip();
        var last = default(GpuTime);

        for (var value = 1UL; value <= 10; value++)
        {
            Submit(value % 2 == 0 ? _pool : _otherPool, value, true);
            if (value > 1)
            {
                _finished.Wait(value - 1);
                var time = Take(value - 1);
                Assert.Equal(value - 1, time.CompletionValue);
                Assert.True(time.EndTicks > last.EndTicks);
                last = time;
            }
        }

        _finished.Wait(10);
    }

    [Fact]
    public void WhenTheTimesAreCleared_ThenOnlyLaterOnesAreTaken()
    {
        InitializeOrSkip();
        Submit(1, true);
        Submit(2, true);

        GpuTimes.Clear();
        Submit(3, true);

        Assert.Equal(3UL, Take(3).CompletionValue);
    }

    private static GpuTime Take(ulong completedValue)
    {
        GpuTime time;
        var attemptCount = 0;
        while (!GpuTimes.TryTake(completedValue, out time))
        {
            attemptCount++;
            Assert.True(attemptCount < MaximumAttemptCount, "The GPU's time didn't come.");
            System.Threading.Thread.Sleep(1);
        }

        return time;
    }

    private void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        Assert.SkipUnless(GpuBackend.HasTimes, "This computer's driver can't give the GPU's times.");
        _otherPool = Gpu.CreateCommandPool().Value;
        _pool = Gpu.CreateCommandPool().Value;
        _finished = Gpu.CreateTimeline().Value;
        _target = Gpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
    }

    private void Submit(ulong value, bool isTimed)
    {
        Submit(_pool, value, isTimed);
        _finished.Wait(value);
    }

    private void Submit(
        GpuCommandPool pool,
        ulong value,
        bool isTimed)
    {
        pool.Reset();
        var commands = pool.Begin(isTimed);
        var renderPass = new GpuRenderPass { ColorTarget = _target };
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, _finished, value);
    }
}
