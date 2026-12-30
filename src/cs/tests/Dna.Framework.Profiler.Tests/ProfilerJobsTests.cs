// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerJobsTests : IDisposable
{
    public ProfilerJobsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        LogMessages.Release();
    }

    [Fact]
    public void WhenMoreJobsRunThanTheProfilerHasRoomFor_ThenTheRestAreOtherJobsAndItWarnsOnce()
    {
        Start();

        for (var number = 0; number < Profiler.MaximumJobCount + 2; number++)
        {
            var name = new StringInline("Job "u8);
            Assert.True(name.Append(number));
            Profiler.AddJob(name, 1, 1);
        }

        MarkFrames(Profiler.AverageFrameCount);

        var jobs = ListJobs();
        Assert.Equal(Profiler.MaximumJobCount + 1, jobs.Length);
        Assert.Equal("Other jobs x0.06666667 of 0.06666667", jobs[^1]);
        Assert.Contains("64 jobs", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static void MarkFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            ProfiledFrames.MarkNext();
        }
    }

    private static string[] ListJobs()
    {
        var jobs = Profiler.Jobs;
        var lines = new string[jobs.Length];
        for (var i = 0; i < jobs.Length; i++)
        {
            var name = jobs[i].Name;
            var text = Utf8Strings.ToString(name);
            lines[i] = text + " x" + Utf8Strings.ToString(jobs[i].CountPerFrame) + " of " + Utf8Strings.ToString(jobs[i].BatchCountPerFrame);
        }

        return lines;
    }
}
