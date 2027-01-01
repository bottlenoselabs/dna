// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class HotReloadFunctionsTests : IDisposable
{
    private static readonly LocalTime StartTime = new(2026, 1, 1, 12, 0, 0);

    private HotReload _hotReload;
    private Diagnostics _diagnostics;

    public HotReloadFunctionsTests()
    {
        TestMemory.InitializeShared();
        _hotReload = HotReload.Create();
        _diagnostics = Diagnostics.Create();
    }

    public void Dispose()
    {
        _hotReload.Destroy();
        _diagnostics.Destroy();
    }

    [Theory]
    [InlineData("reload shaders/sprite.frag.metal.spv", true, "sprite.frag.metal.spv")]
    [InlineData("reload sounds\\jump.sound", true, "jump.sound")]
    [InlineData("reload wood.tex", true, "wood.tex")]
    [InlineData("reload ", false, "")]
    [InlineData("reload", false, "")]
    [InlineData("clock playing 1 2", false, "")]
    public void GivenAReloadLine_WhenParsed_ThenOnlyValidPathsAreRecorded(
        string line,
        bool expected,
        string expectedAsset)
    {
        var read = HotReloadFunctions.TryReadReload(
            ref _hotReload,
            Encoding.UTF8.GetBytes(line).AsSpan(),
            StartTime);

        Assert.Equal(expected, read);
        if (expected)
        {
            Assert.Equal(1, _hotReload.Events.Count);
            Assert.Equal(HotReloadEventKind.Reloaded, _hotReload.Events[0].Kind);
            Assert.Equal(expectedAsset, Encoding.UTF8.GetString(HotReloadFunctions.GetAsset(_hotReload, _hotReload.Events[0]).AsUtf8()));
            Assert.True(_hotReload.HasSuccessFlash);
        }
        else
        {
            Assert.True(_hotReload.Events.IsEmpty);
        }
    }

    [Fact]
    public void GivenTextThatIsTooLong_WhenAnEventIsRecorded_ThenNoCharacterIsCutInTwo()
    {
        var asset = new string('a', HotReload.MaximumAssetBytes - 1);
        var error = new string('e', HotReload.MaximumErrorBytes - 1);

        HotReloadFunctions.RecordEvent(
            ref _hotReload,
            HotReloadEventKind.Failed,
            Encoding.UTF8.GetBytes(asset + "é"),
            Encoding.UTF8.GetBytes(error + "é"),
            0,
            StartTime);

        var recorded = _hotReload.Events[0];
        Assert.Equal(asset, Encoding.UTF8.GetString(HotReloadFunctions.GetAsset(_hotReload, recorded).AsUtf8()));
        Assert.Equal(error, Encoding.UTF8.GetString(HotReloadFunctions.GetError(_hotReload, recorded).AsUtf8()));
    }

    [Fact]
    public void GivenMoreThanEightEvents_WhenRecorded_ThenTheNewestEightAreKeptInOrder()
    {
        for (var i = 1; i <= 10; i++)
        {
            HotReloadFunctions.RecordEvent(
                ref _hotReload,
                HotReloadEventKind.Reloaded,
                Encoding.UTF8.GetBytes($"asset-{i}"),
                default,
                i * 100,
                StartTime + TimeSpan.FromSeconds(i));
        }

        Assert.Equal(HotReload.MaximumEventCount, _hotReload.Events.Count);
        for (var i = 0; i < HotReload.MaximumEventCount; i++)
        {
            var expectedNumber = 10 - i;
            var actual = Encoding.UTF8.GetString(HotReloadFunctions.GetAsset(_hotReload, _hotReload.Events[i]).AsUtf8());
            Assert.Equal($"asset-{expectedNumber}", actual);
            Assert.Equal(expectedNumber * 100, _hotReload.Events[i].Milliseconds);
        }
    }

    [Theory]
    [InlineData("Building", (int)HotReloadCodeState.Building)]
    [InlineData("Failed", (int)HotReloadCodeState.Failed)]
    [InlineData("Unchanged", (int)HotReloadCodeState.Unchanged)]
    [InlineData("Ready", (int)HotReloadCodeState.Ready)]
    [InlineData("Other", (int)HotReloadCodeState.Ready)]
    public void GivenCodeStateText_WhenParsed_ThenItMatchesTheExpectedState(string text, int expected)
    {
        var actual = HotReloadFunctions.ParseCodeState(Encoding.UTF8.GetBytes(text));

        Assert.Equal((HotReloadCodeState)expected, actual);
    }

    [Fact]
    public void GivenCodeBuildsAndThenSucceeds_WhenApplied_ThenDurationAndReloadEventAreRecorded()
    {
        HotReloadFunctions.ApplyCodeState(
            ref _hotReload,
            "Building"u8,
            ref _diagnostics,
            "/game"u8,
            StartTime);
        HotReloadFunctions.ApplyCodeState(
            ref _hotReload,
            "Ready"u8,
            ref _diagnostics,
            "/game"u8,
            StartTime + TimeSpan.FromMilliseconds(400));

        Assert.Equal(HotReloadCodeState.Ready, _hotReload.CodeState);
        Assert.Equal(1, _hotReload.Events.Count);
        Assert.Equal("Code", Encoding.UTF8.GetString(HotReloadFunctions.GetAsset(_hotReload, _hotReload.Events[0]).AsUtf8()));
        Assert.Equal(400, _hotReload.Events[0].Milliseconds);
        Assert.True(_hotReload.HasSuccessFlash);
    }

    [Fact]
    public void GivenCodeFails_WhenAppliedTwiceAndThenFixed_ThenErrorsAreLoggedOnceAndCleared()
    {
        ReadOnlySpan<byte> failure = "Failed\n12:00:01.000\tPlayer.cs(10,5)\tCS0103: unknown\n12:00:01.000\tEnemy.cs(4,1)\tCS1002: expected semicolon"u8;

        HotReloadFunctions.ApplyCodeState(
            ref _hotReload,
            failure,
            ref _diagnostics,
            "/game"u8,
            StartTime);
        HotReloadFunctions.ApplyCodeState(
            ref _hotReload,
            failure,
            ref _diagnostics,
            "/game"u8,
            StartTime + TimeSpan.FromSeconds(1));

        Assert.Equal(HotReloadCodeState.Failed, _hotReload.CodeState);
        Assert.Equal(2, _hotReload.CodeErrorCount);
        Assert.Equal(2, _diagnostics.ErrorCount);
        Assert.Equal(1, _hotReload.Events.Count);
        Assert.Equal(HotReloadEventKind.Failed, _hotReload.Events[0].Kind);
        Assert.Equal("CS0103: unknown", Encoding.UTF8.GetString(HotReloadFunctions.GetError(_hotReload, _hotReload.Events[0]).AsUtf8()));

        HotReloadFunctions.ApplyCodeState(
            ref _hotReload,
            "Ready"u8,
            ref _diagnostics,
            "/game"u8,
            StartTime + TimeSpan.FromSeconds(2));

        Assert.Equal(HotReloadCodeState.Ready, _hotReload.CodeState);
        Assert.Equal(0, _hotReload.CodeErrorCount);
        Assert.Equal(HotReloadEventKind.Reloaded, _hotReload.Events[0].Kind);
    }

    [Fact]
    public void GivenAssetListWithProblems_WhenAppliedAndFixed_ThenFailedCountTracksProblems()
    {
        ReadOnlySpan<byte> failing =
            "shaders/a.slang\tshaders/a.spv\t10\t0\t\t\tLine 4: unknown symbol\n"u8;
        ReadOnlySpan<byte> fixedList =
            "shaders/a.slang\tshaders/a.spv\t10\t20\t2026-01-01 12:00\tabc123\n"u8;

        HotReloadFunctions.ApplyAssetList(ref _hotReload, failing, StartTime);

        Assert.Equal(1, _hotReload.FailedAssetCount);
        Assert.Equal(1, _hotReload.Events.Count);
        Assert.Equal("a.slang", Encoding.UTF8.GetString(HotReloadFunctions.GetAsset(_hotReload, _hotReload.Events[0]).AsUtf8()));
        Assert.Equal("Line 4: unknown symbol", Encoding.UTF8.GetString(HotReloadFunctions.GetError(_hotReload, _hotReload.Events[0]).AsUtf8()));

        HotReloadFunctions.ApplyAssetList(ref _hotReload, fixedList, StartTime + TimeSpan.FromSeconds(1));

        Assert.Equal(0, _hotReload.FailedAssetCount);
    }

    [Fact]
    public void GivenHotReloadStates_WhenStatusIsWritten_ThenPriorityOrderMatchesDesign()
    {
        _hotReload.IsActive = true;
        _hotReload.Assetyard.CanStart = true;

        AssertStatus("Hot reload on", UiIcon.Bolt);

        _hotReload.IsEnabled = false;
        AssertStatus("Hot reload off", UiIcon.Bolt);

        _hotReload.IsEnabled = true;
        HotReloadFunctions.RecordEvent(
            ref _hotReload,
            HotReloadEventKind.Reloaded,
            "wood.tex"u8,
            default,
            400,
            StartTime);
        AssertStatus("Reloaded wood.tex · 0.4 s", UiIcon.Success);

        _hotReload.CodeState = HotReloadCodeState.Unchanged;
        AssertStatus("No change: rebuild game", UiIcon.Warning);

        _hotReload.CodeState = HotReloadCodeState.Building;
        AssertStatus("Building code", UiIcon.Refresh);

        _hotReload.FailedAssetCount = 2;
        AssertStatus("2 failed to reload", UiIcon.Error);

        _hotReload.CodeState = HotReloadCodeState.Failed;
        AssertStatus("Code failed", UiIcon.Error);
    }

    [Fact]
    public void GivenNoGameHasStarted_WhenUpdated_ThenItDoesNotFail()
    {
        var run = GameRun.Create();

        HotReloadFunctions.Update(
            ref _hotReload,
            run,
            ref _diagnostics,
            true,
            StartTime);

        var isActive = _hotReload.IsActive;
        var isRunning = _hotReload.IsRunning;
        run.Destroy();
        Assert.False(isActive);
        Assert.False(isRunning);
    }

    [Fact]
    public void GivenSuccessFlash_WhenFiveSecondsPass_ThenItReturnsToHotReloadOn()
    {
        _hotReload.IsActive = true;
        _hotReload.Assetyard.CanStart = true;
        HotReloadFunctions.RecordEvent(
            ref _hotReload,
            HotReloadEventKind.Reloaded,
            "jump.sound"u8,
            default,
            0,
            StartTime);

        HotReloadFunctions.ExpireFlash(ref _hotReload, StartTime + TimeSpan.FromMilliseconds(4999));
        Assert.True(_hotReload.HasSuccessFlash);
        AssertStatus("Reloaded jump.sound", UiIcon.Success);

        HotReloadFunctions.ExpireFlash(ref _hotReload, StartTime + TimeSpan.FromSeconds(5));
        Assert.False(_hotReload.HasSuccessFlash);
        AssertStatus("Hot reload on", UiIcon.Bolt);
    }

    private void AssertStatus(string expectedText, UiIcon expectedIcon)
    {
        HotReloadFunctions.WriteStatus(
            _hotReload,
            _hotReload.Label,
            out var icon,
            out _);

        Assert.Equal(expectedIcon, icon);
        Assert.Equal(expectedText, Encoding.UTF8.GetString(_hotReload.Label.AsUtf8()));
    }
}
