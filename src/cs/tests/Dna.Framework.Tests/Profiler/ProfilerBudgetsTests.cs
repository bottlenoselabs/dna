// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class ProfilerBudgetsTests : IDisposable
{
    private const float Share = 0.25f;
    private const float OtherShare = 0.5f;
    private const float Tolerance = 0.000001f;

    private static readonly TimeSpan FrameTimeBudget = TimeSpan.FromHours(1);
    private static readonly TimeSpan SlowTime = TimeSpan.FromMinutes(30);

    public ProfilerBudgetsTests()
    {
        LogMessages.Capture();
        TestMemory.InitializeShared();
        Profiler.SetFrameTimeBudget(FrameTimeBudget);
    }

    public void Dispose()
    {
        Profiler.Stop();
        ProfiledFrames.MarkNext();
        Profiler.SetFrameTimeBudget(default);
        LogMessages.Release();
    }

    [Fact]
    public void GivenSystemsWithBudgets_WhenTheyRun_ThenEachBudgetIsAShareOfTheFrame()
    {
        var world = World.Create("Planet"u8);
        world.AddSystem(new BudgetedSystem { Time = SlowTime });
        world.AddSystem(default(OtherBudgetedSystem), SystemPhase.OnStore);
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            ProfiledFrames.MarkNext();
        }

        var blocks = Profiler.Blocks;
        var lines = ListBlocks();
        world.Destroy();

        string[] expected =
        [
            "Frame",
            "  Planet",
            "    OnUpdate",
            "      BudgetedSystem budget 25% over 30",
            "    OnStore",
            "      OtherBudgetedSystem budget 50%"
        ];
        Assert.Equal(expected, lines);
        Assert.Equal(Share * (float)FrameTimeBudget.TotalSeconds, blocks[3].BudgetSeconds, Tolerance);
        Assert.Equal(Share + OtherShare, blocks[0].GivenBudgetShare, Tolerance);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAParallelSystem_WhenItRuns_ThenItsBlockHasTheCoresThatItsBatchesKeptBusy()
    {
        Assert.False(Jobs.Initialize(3).IsError);
        var world = World.Create("Parallel"u8);
        for (var i = 0; i < 1000; i++)
        {
            _ = world.CreateEntity().Set(default(TestPosition));
        }

        world.AddSystem(default(BudgetedParallelSystem), world.Query<TestPosition>());
        Start();

        for (var frame = 0; frame < Profiler.AverageFrameCount; frame++)
        {
            world.Progress();
            ProfiledFrames.MarkNext();
        }

        var blocks = Profiler.Blocks.ToArray();
        var lines = ListBlocks();
        world.Destroy();
        Jobs.Shutdown();

        Assert.Equal(["Frame", "  Parallel", "    OnUpdate", "      BudgetedParallelSystem budget 100%"], lines);
        Assert.True(blocks[3].Cores > 0, string.Create(CultureInfo.InvariantCulture, $"{blocks[3].Cores}"));
        Assert.Equal(0, blocks[1].Cores);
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
            var indent = new string(' ', blocks[i].Depth * 2);
            var name = Encoding.UTF8.GetString(blocks[i].Name.AsUtf8());
            var budget = blocks[i].BudgetShare > 0 ? string.Create(CultureInfo.InvariantCulture, $" budget {blocks[i].BudgetShare * 100:0.#}%") : string.Empty;
            var over = blocks[i].OverBudgetFrameCount > 0 ? string.Create(CultureInfo.InvariantCulture, $" over {blocks[i].OverBudgetFrameCount}") : string.Empty;
            lines[i] = indent + name + budget + over;
        }

        return lines;
    }
}
