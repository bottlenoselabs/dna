// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class HotReloadTests : IDisposable
{
    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly DirectoryInfo _cookedFolder = Directory.CreateTempSubdirectory("dna-hot-reload-");

    public HotReloadTests()
    {
        System.IO.File.WriteAllText(CookedAssetsFile, _cookedFolder.FullName);
    }

    public void Dispose()
    {
        HotReload.Shutdown();
        System.IO.File.Delete(CookedAssetsFile);
        _cookedFolder.Delete(true);
    }

    [Fact]
    public void GivenAWatchedCookedFolder_WhenAssetsAreCookedAgain_ThenTheyAreCounted()
    {
        Assert.False(HotReload.Initialize().IsError);
        Assert.Equal(0, HotReload.AssetChangeCount);

        Cook();

        Assert.True(WaitForCooked());
    }

    [Fact]
    public void GivenAWatchedCookedFolder_WhenNothingIsCooked_ThenNothingIsCounted()
    {
        Assert.False(HotReload.Initialize().IsError);

        HotReload.Poll();

        Assert.Equal(0, HotReload.AssetChangeCount);
    }

    [Fact]
    public void GivenAssetsThatWereCookedAgain_WhenItIsInitializedAgain_ThenTheyAreNotCounted()
    {
        Assert.False(HotReload.Initialize().IsError);
        Cook();
        Assert.True(WaitForCooked());
        HotReload.Shutdown();

        Assert.False(HotReload.Initialize().IsError);

        Assert.Equal(0, HotReload.AssetChangeCount);
    }

    [Fact]
    public void GivenACookedFolderThatIsNotThere_WhenItIsInitialized_ThenItIsAnError()
    {
        System.IO.File.WriteAllText(CookedAssetsFile, Path.Combine(_cookedFolder.FullName, "missing"));

        var initialized = HotReload.Initialize();

        Assert.True(initialized.IsError);
    }

    [Fact]
    public void GivenAGameWithoutACookedFolder_WhenItIsInitialized_ThenItIsNoError()
    {
        System.IO.File.Delete(CookedAssetsFile);

        var initialized = HotReload.Initialize();

        Assert.False(initialized.IsError);
    }

    [Fact]
    public void GivenAReloadedAsset_WhenEventsArePolled_ThenItIsTakenOnce()
    {
        Assert.False(HotReload.Initialize().IsError);
        PushAsset("textures/wood.texture"u8);

        Assert.True(HotReload.PollEvent(out var reloadEvent));

        Assert.Equal(HotReloadEventType.AssetReloaded, reloadEvent.Type);
        Assert.Equal("textures/wood.texture", Encoding.UTF8.GetString(reloadEvent.Path.AsUtf8()));
        Assert.False(HotReload.PollEvent(out _));
    }

    [Fact]
    public void GivenMoreEventsThanAreKept_WhenTheyArePolled_ThenTheNewestAreInOrder()
    {
        Assert.False(HotReload.Initialize().IsError);
        for (var i = 0; i < HotReloadQueue.Capacity + 3; i++)
        {
            PushAsset(Encoding.UTF8.GetBytes($"{i}.texture"));
        }

        var paths = PollPaths();

        Assert.Equal(Enumerable.Range(3, HotReloadQueue.Capacity).Select(static i => $"{i}.texture"), paths);
    }

    [Fact]
    public void GivenAnAssetWithoutAPath_WhenEventsArePolled_ThenThereIsNone()
    {
        Assert.False(HotReload.Initialize().IsError);
        PushAsset(default);

        Assert.False(HotReload.PollEvent(out _));
    }

    [Fact]
    public void GivenAGameWithoutACookedFolder_WhenAnAssetIsPushed_ThenItIsNotKept()
    {
        System.IO.File.Delete(CookedAssetsFile);
        Assert.False(HotReload.Initialize().IsError);

        PushAsset("textures/wood.texture"u8);

        Assert.False(HotReload.PollEvent(out _));
    }

    [Fact]
    public void GivenAnEvent_WhenItIsShutDown_ThenTheEventIsGoneAndItsMemoryIsFreed()
    {
        Assert.False(HotReload.Initialize().IsError);
        HotReload.Shutdown();
        var allocatedBytes = Memory.Allocator.AllocatedBytes;
        Assert.False(HotReload.Initialize().IsError);
        PushAsset("textures/wood.texture"u8);

        HotReload.Shutdown();

        Assert.False(HotReload.PollEvent(out _));
        Assert.Equal(allocatedBytes, Memory.Allocator.AllocatedBytes);
    }

    private static void PushAsset(StringSpan path)
    {
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, path));
    }

    private static List<string> PollPaths()
    {
        var paths = new List<string>();
        while (HotReload.PollEvent(out var reloadEvent))
        {
            paths.Add(Encoding.UTF8.GetString(reloadEvent.Path.AsUtf8()));
        }

        return paths;
    }

    private static bool WaitForCooked()
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(5))
        {
            HotReload.Poll();
            if (HotReload.AssetChangeCount > 0)
            {
                return true;
            }

            System.Threading.Thread.Sleep(10);
        }

        return false;
    }

    private void Cook()
    {
        System.IO.File.WriteAllText(Path.Combine(_cookedFolder.FullName, ".assets"), "1");
    }
}
