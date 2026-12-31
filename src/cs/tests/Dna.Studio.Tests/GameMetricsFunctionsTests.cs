// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class GameMetricsFunctionsTests : IDisposable
{
    private GameMetrics _metrics;

    public GameMetricsFunctionsTests()
    {
        TestMemory.InitializeShared();
        _metrics = GameMetrics.Create();
    }

    public void Dispose()
    {
        _metrics.Destroy();
    }

    [Fact]
    public void GivenAFullSnapshot_WhenParsed_ThenFramesBlocksJobsWorkersBudgetsAndAllocatorsAreRead()
    {
        string[] lines =
        [
            "perf begin",
            "perf head\t1\t120\t16.667\t67108864\t33554432\t1",
            "perf frames\t8.50\t12.25",
            "perf frames\t17.00",
            "perf block\t1\t2.00\t5.500\t9.250\t1.50\t128\t4.000\t3\tRender frame",
            "perf job\t2.125\t4.00\t1.00\t3.500\tUpdate physics",
            "perf worker\t1.750\t3.00",
            "perf budget\t16777216\t8388608\t10485760\t2\tTextures",
            "perf alloc\t7\t1024\t2048\t4096\t5\t10\t5\tTextures\tGpu alloc",
            "perf end"
        ];

        foreach (var line in lines)
        {
            Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, Encoding.UTF8.GetBytes(line).AsSpan()));
        }

        Assert.True(_metrics.HasData);
        Assert.False(_metrics.IsWaiting);
        Assert.False(_metrics.IsReading);
        Assert.True(_metrics.IsRecording);
        Assert.Equal(120, _metrics.TimedFrameCount);
        Assert.Equal(16.667f, _metrics.FrameBudgetMilliseconds, 3);
        Assert.Equal(67108864, _metrics.MemorySize);
        Assert.Equal(33554432, _metrics.MemoryGivenBytes);
        Assert.True(_metrics.IsMemoryStruggling);

        Assert.Equal(3, _metrics.FrameMilliseconds.Count);
        Assert.Equal(17f, _metrics.FrameMilliseconds[2], 2);

        Assert.Equal(1, _metrics.Blocks.Count);
        Assert.Equal("Render frame", Encoding.UTF8.GetString(_metrics.Blocks[0].Name.AsUtf8()));
        Assert.Equal(3, _metrics.Blocks[0].OverBudgetFrameCount);
        Assert.Equal(1, GameMetricsFunctions.CountBlocksOverBudget(_metrics));

        Assert.Equal(1, _metrics.Jobs.Count);
        Assert.Equal("Update physics", Encoding.UTF8.GetString(_metrics.Jobs[0].Name.AsUtf8()));

        Assert.Equal(1, _metrics.Workers.Count);
        Assert.Equal(1.75f, _metrics.Workers[0].MillisecondsPerFrame, 3);

        Assert.Equal(1, _metrics.Budgets.Count);
        Assert.Equal("Textures", Encoding.UTF8.GetString(_metrics.Budgets[0].Name.AsUtf8()));
        Assert.Equal(8f, _metrics.MemoryMegabytes[0], 2);

        Assert.Equal(1, _metrics.Allocators.Count);
        Assert.Equal(7u, _metrics.Allocators[0].Id);
        Assert.Equal("Gpu alloc", Encoding.UTF8.GetString(_metrics.Allocators[0].Name.AsUtf8()));
    }

    [Fact]
    public void GivenAnUnrelatedLine_WhenParsed_ThenItIsIgnored()
    {
        var read = GameMetricsFunctions.TryReadLine(ref _metrics, "clock playing 10 166"u8);

        Assert.False(read);
        Assert.False(_metrics.HasData);
    }

    [Fact]
    public void GivenANameThatIsTooLong_WhenParsed_ThenNoCharacterIsCutInTwo()
    {
        var letters = new string('a', StringInline.MaximumLength - 1);

        Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, "perf begin"u8));
        Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, Encoding.UTF8.GetBytes($"perf budget\t1\t1\t1\t1\t{letters}é")));
        Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, "perf end"u8));

        Assert.Equal(letters, Encoding.UTF8.GetString(_metrics.Budgets[0].Name.AsUtf8()));
    }

    [Fact]
    public void GivenMoreThan240MemorySnapshots_WhenEnded_ThenHistoryKeepsTheNewest240()
    {
        for (var i = 1; i <= GameMetrics.MaximumMemoryHistoryCount + 5; i++)
        {
            Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, "perf begin"u8));
            Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, "perf head\t0\t0\t0\t67108864\t0\t0"u8));
            var budgetLine = Encoding.UTF8.GetBytes($"perf budget\t67108864\t{i * GameMetricsFunctions.Megabyte}\t0\t0\tGame");
            Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, budgetLine));
            Assert.True(GameMetricsFunctions.TryReadLine(ref _metrics, "perf end"u8));
        }

        Assert.Equal(GameMetrics.MaximumMemoryHistoryCount, _metrics.MemoryMegabytes.Count);
        Assert.Equal(6f, _metrics.MemoryMegabytes[0], 2);
        Assert.Equal(GameMetrics.MaximumMemoryHistoryCount + 5f, _metrics.MemoryMegabytes[^1], 2);
    }

    [Theory]
    [InlineData(512, "512 B")]
    [InlineData(2048, "2.0 KB")]
    [InlineData(5 * 1024 * 1024, "5.0 MB")]
    [InlineData(2L * 1024 * 1024 * 1024, "2.0 GB")]
    public void GivenAByteCount_WhenFormatted_ThenItUsesReadableUnits(long bytes, string expected)
    {
        _metrics.Label.Clear();

        GameMetricsFunctions.AppendBytes(_metrics.Label, bytes);

        Assert.Equal(expected, Encoding.UTF8.GetString(_metrics.Label.AsUtf8()));
    }

    [Theory]
    [InlineData(0.5f, 1f)]
    [InlineData(1.2f, 2f)]
    [InlineData(3.4f, 5f)]
    [InlineData(16.6f, 20f)]
    public void GivenASlowestFrameTime_WhenPlotMaximumIsChosen_ThenItRoundsUpToNiceStep(float slowest, float expected)
    {
        Assert.Equal(expected, GameMetricsFunctions.GetPlotMaximum(slowest));
    }
}
