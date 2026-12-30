// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class JobSignalTests : IDisposable
{
    private static JobSignal _sharedSignal;

    public JobSignalTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAJobAfterASignal_WhenTheSignalIsSent_ThenTheJobRuns()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var counts = stackalloc int[1];
        var signal = Jobs.CreateSignal();
        var job = Jobs.Schedule(new CountingJob { Counts = counts }, signal.Job);
        Assert.False(signal.IsSent);

        signal.Send();
        job.Wait();

        Assert.True(signal.IsSent);
        unsafe
        {
            Assert.Equal(1, *counts);
        }
    }

    [Fact]
    public void GivenAJobThatWaitsForASignal_WhenThereIsOneWorker_ThenOtherJobsRunMeanwhile()
    {
        Assert.False(Jobs.Initialize(1).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        unsafe
        {
            var signal = Jobs.CreateSignal();
            *waitedFor = signal.Job;
            var waitingJob = new PointedWaitingJob
            {
                WaitsFor = waitedFor,
                DoneCount = doneCount
            };
            var waiting = Jobs.Schedule(waitingJob);
            var other = Jobs.Schedule(new CountingJob { Counts = counts });

            var isOtherDone = IsDoneSoon(other);
            var isWaitingDone = waiting.IsDone;
            signal.Send();
            waiting.Wait();

            Assert.True(isOtherDone);
            Assert.False(isWaitingDone);
            Assert.Equal(1, *doneCount);
        }
    }

    [Fact]
    public void GivenAThreadThatWaitsForASignal_WhenAnotherThreadSendsIt_ThenItGoesOn()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        _sharedSignal = Jobs.CreateSignal();
        Result<Thread> thread;
        unsafe
        {
            thread = Thread.Start(&SendSharedSignal, ThreadWork.Frame);
        }

        _sharedSignal.Job.Wait();

        Assert.True(_sharedSignal.IsSent);
        thread.Value.Join();
    }

    [Fact]
    public void GivenASignalThatWasSent_WhenItIsSentAgain_ThenItSendsNoOther()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        var first = Jobs.CreateSignal();
        first.Send();
        var second = Jobs.CreateSignal();

        first.Send();

        Assert.False(second.IsSent);
        second.Send();
        Assert.True(second.IsSent);
    }

    [Fact]
    public void GivenAsManyUnsentSignalsAsThereCanBe_WhenAnotherIsCreated_ThenItIsAProblem()
    {
        Assert.False(Jobs.Initialize(0).IsError);
        for (var i = 0; i < Jobs.MaximumUnsentSignalCount; i++)
        {
            Assert.False(Jobs.CreateSignal().IsSent);
        }

        var signal = Jobs.CreateSignal();

        Assert.True(signal.IsSent);
        Assert.Contains("256 signals", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenADefaultSignalIsSent_ThenNothingHappens()
    {
        var signal = default(JobSignal);

        signal.Send();

        Assert.True(signal.IsSent);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenTheOnlyWorkerSleepsUntilAJobIsDone_WhenThatJobBecomesReady_ThenTheWorkerRunsIt()
    {
        Assert.False(Jobs.Initialize(1).IsError);
        var waitedFor = stackalloc Job[1];
        var doneCount = stackalloc int[1];
        var counts = stackalloc int[1];
        unsafe
        {
            var signal = Jobs.CreateSignal();
            *waitedFor = Jobs.Schedule(new CountingJob { Counts = counts }, signal.Job);
            var waitingJob = new PointedWaitingJob
            {
                WaitsFor = waitedFor,
                DoneCount = doneCount
            };
            var waiting = Jobs.Schedule(waitingJob);
            Thread.Sleep(5);

            signal.Send();

            var isDone = IsDoneSoon(waiting);
            waiting.Wait();
            Assert.True(isDone);
        }
    }

    private static bool IsDoneSoon(Job job)
    {
        for (var i = 0; i < 5_000 && !job.IsDone; i++)
        {
            Thread.Sleep(1);
        }

        return job.IsDone;
    }

    private static void SendSharedSignal()
    {
        Thread.Sleep(2);
        _sharedSignal.Send();
        Memory.EndThread();
    }
}
