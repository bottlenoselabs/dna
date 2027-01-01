// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerTests : IDisposable
{
    public ProfilerTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        ProfiledFrames.Stop();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTheBuildFilesAreRead_ThenTheySpellTheSwitchAsTheProfilerDoes()
    {
        var targets = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ZeroCSharp.targets"));
        var isInTheGamesSettings = AppContext.TryGetSwitch(Profiler.IsEnabledSwitch, out var isEnabled);

        Assert.True(isInTheGamesSettings);
        Assert.True(isEnabled);
        Assert.True(Profiler.IsEnabled);
        Assert.Equal(Profiler.IsEnabledSwitch, FeatureSwitches.IsEnabledProfilerName);
        Assert.Contains($"_DnaZeroFeature Include=\"{Profiler.IsEnabledSwitch}=$(IsEnabledProfiler)\"", targets, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAWorldWithSystems_WhenItProgresses_ThenItsPhasesAndSystemsAreTimed()
    {
        var world = World.Create("Systems"u8);
        world.Set(default(TestRecord));
        world.AddSystem(new RecordingSystem { Number = 1 });
        world.AddSystem(new RecordingSystem { Number = 2 });
        world.AddSystem(new RecordingSystem { Number = 3 }, SystemPhase.OnStore);
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            ProfiledFrames.MarkNext();
        }

        var blocks = ListBlocks();
        world.Destroy();

        Assert.Equal(["Frame x1", "  Systems x1", "    OnUpdate x1", "      RecordingSystem x2", "    OnStore x1", "      RecordingSystem x1"], blocks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASystemThatDoesNotRunYet_WhenItsWorldProgresses_ThenItIsNotTimed()
    {
        var world = World.Create("Systems"u8);
        world.Set(default(TestRecord));
        world.AddSystem(new RecordingSystem { Number = 1 });
        world.AddSystem(default(YearlySystem), SystemPhase.OnStore);
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            ProfiledFrames.MarkNext();
        }

        var blocks = ListBlocks();
        world.Destroy();

        Assert.Equal(["Frame x1", "  Systems x1", "    OnUpdate x1", "      RecordingSystem x1"], blocks);
    }

    [Fact]
    public void WhenAJobRunsOnEntities_ThenItIsListedByItsOwnTypesName()
    {
        Assert.False(Jobs.Initialize(3).IsError);
        JobTypeName<MovingJob>.Value = new StringInline("MovingJob"u8);
        var world = World.Create("Jobs"u8);
        _ = world.CreateEntity().Set(new TestPosition { X = 1 }).Set(new TestSpeed { Value = 2 });
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Schedule(default(MovingJob), world.Query<TestPosition, TestSpeed>(), 64).Wait();
            ProfiledFrames.MarkNext();
        }

        var jobs = Profiler.Jobs.ToArray();
        world.Destroy();
        Jobs.Shutdown();

        var job = Assert.Single(jobs);
        Assert.Equal("MovingJob", Utf8Strings.ToString(job.Name));
        Assert.Equal(1, job.CountPerFrame);
        Assert.Equal(1, job.BatchCountPerFrame);
    }

    private static void Start()
    {
        Profiler.Start();
        ProfiledFrames.MarkNext();
    }

    private static string[] ListBlocks()
    {
        var blocks = Profiler.Blocks;
        var lines = new string[blocks.Length];
        for (var i = 0; i < blocks.Length; i++)
        {
            var name = blocks[i].Name;
            var indent = new string(' ', blocks[i].Depth * 2);
            var text = Encoding.UTF8.GetString(name.AsUtf8());
            var ranFrames = blocks[i].RanFrameCount < Profiler.AverageFrameCount ? string.Create(CultureInfo.InvariantCulture, $" in {blocks[i].RanFrameCount}") : string.Empty;
            lines[i] = string.Create(CultureInfo.InvariantCulture, $"{indent}{text} x{blocks[i].CountPerFrame}{ranFrames}");
        }

        return lines;
    }
}
