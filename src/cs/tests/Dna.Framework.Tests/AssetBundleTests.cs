// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using SystemProcess = System.Diagnostics.Process;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AssetBundleTests : IDisposable
{
    private const int ManyTimes = 100;
    private const string CookedMusic = "\u0001\0\0\0\u0002\0\0\0abcd";

    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");
    private static readonly string BundlesFolder = Path.Combine(AppContext.BaseDirectory, "assets");

    private readonly string _cookedFolder = Path.Combine(Path.GetTempPath(), "dna-cooked-" + Guid.NewGuid().ToString("N"));
    private readonly string _cookedAssets = File.ReadAllText(CookedAssetsFile);

    private AssetBundle _bundle;

    public AssetBundleTests()
    {
        LogMessages.Capture();
        File.Delete(CookedAssetsFile);
    }

    public void Dispose()
    {
        _bundle.Destroy();
        Assets.CloseMainBundle();
        LogMessages.Release();
        File.WriteAllText(CookedAssetsFile, _cookedAssets);
        DeleteFolder(BundlesFolder);
        DeleteFolder(_cookedFolder);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenABundlesAsset_WhenTheBundleIsLoadedAndDestroyed_ThenItOpensOnlyInBetween(bool isPublished)
    {
        WriteAssets(isPublished, ("levels/cave.bundle/empty.txt", string.Empty), ("levels/cave.bundle/map.txt", "Cave"));
        Assert.False(Assets.Exists("Levels/Cave.bundle/Map.txt"u8));
        Assert.Equal(ErrorCode.FileMissing, Assets.Open("Levels/Cave.bundle/Map.txt"u8).GetSize().Error.Code);
        Assert.Contains("isn't loaded", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);

        Load("Levels/Cave.bundle"u8);

        Assert.True(_bundle.IsAlive);
        Assert.Equal("Cave", TestBundle.ReadAsset("Levels/Cave.bundle/Map.txt"u8));
        Assert.Equal(string.Empty, TestBundle.ReadAsset("Levels/Cave.bundle/Empty.txt"u8));
        Assert.False(Assets.Exists("Levels/Cave.bundle/Missing.txt"u8));

        _bundle.Destroy();

        Assert.False(_bundle.IsAlive);
        Assert.False(Assets.Exists("Levels/Cave.bundle/Map.txt"u8));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenABundleThatIsNotThere_WhenItIsLoaded_ThenItIsMissing(bool isPublished)
    {
        WriteAssets(isPublished, ("cave.bundle/map.txt", "Cave"));

        Assert.Equal(ErrorCode.FileMissing, Assets.LoadBundle("Forest.bundle"u8).Error.Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenALoadedBundle_WhenItIsLoadedAgain_ThenItIsNotSupported(bool isPublished)
    {
        WriteAssets(isPublished, ("cave.bundle/map.txt", "Cave"));
        Load("Cave.bundle"u8);

        Assert.Equal(ErrorCode.NotSupported, Assets.LoadBundle("CAVE.bundle"u8).Error.Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenABundleWhoseSecondLoadWasRefused_WhenItIsDestroyed_ThenItLoadsAgain(bool isPublished)
    {
        WriteAssets(isPublished, ("cave.bundle/map.txt", "Cave"));
        Load("Cave.bundle"u8);
        Assert.Equal(ErrorCode.NotSupported, Assets.LoadBundle("Cave.bundle"u8).Error.Code);

        _bundle.Destroy();

        Load("Cave.bundle"u8);
        Assert.True(_bundle.IsAlive);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivenABundleThatWasDestroyedAndLoadedAgain_WhenTheOldOneIsDestroyed_ThenTheNewOneIsAlive(bool isPublished)
    {
        WriteAssets(isPublished, ("cave.bundle/map.txt", "Cave"));
        Load("Cave.bundle"u8);
        var before = _bundle;
        _bundle.Destroy();
        Load("Cave.bundle"u8);

        before.Destroy();

        Assert.False(before.IsAlive);
        Assert.True(_bundle.IsAlive);
    }

    [Theory]
    [InlineData("Cave")]
    [InlineData("Cave.bundle/Map.txt")]
    [InlineData("Cave.bundle/Inner.bundle")]
    [InlineData("../Cave.bundle")]
    public void GivenAPathThatIsNotABundles_WhenItIsLoaded_ThenItIsNotParsed(string path)
    {
        WriteAssets(true, ("cave.bundle/map.txt", "Cave"));

        Assert.Equal(ErrorCode.NotParsed, Assets.LoadBundle(Encoding.UTF8.GetBytes(path)).Error.Code);
    }

    [Fact]
    public void GivenMusicInALoadedBundle_WhenItIsOpened_ThenItIsNotSupported()
    {
        WriteAssets(true, ("cave.bundle/cave.music", CookedMusic));
        Load("cave.bundle"u8);

        Assert.Equal(ErrorCode.NotSupported, MusicFile.Open("cave.bundle/cave.music"u8).Error.Code);
    }

    [Fact]
    public void GivenThreeLoadedBundles_WhenTheFirstAndLastAreDestroyed_ThenTheOthersAreStillRead()
    {
        WriteAssets(true, ("a.bundle/a.txt", "A"), ("b.bundle/b.txt", "B"), ("c.bundle/c.txt", "C"));
        var first = Assets.LoadBundle("a.bundle"u8).Value;
        Load("b.bundle"u8);
        var last = Assets.LoadBundle("c.bundle"u8).Value;

        first.Destroy();

        Assert.Equal("B", TestBundle.ReadAsset("b.bundle/b.txt"u8));
        Assert.Equal("C", TestBundle.ReadAsset("c.bundle/c.txt"u8));
        last.Destroy();
        Assert.Equal("B", TestBundle.ReadAsset("b.bundle/b.txt"u8));
    }

    [Fact]
    public void GivenAsManyLoadedBundlesAsThereCanBe_WhenAnotherIsLoaded_ThenItIsOutOfRange()
    {
        WriteAssets(true, ("another.bundle/a.txt", "A"));
        var bundles = LoadAsManyAsThereCanBe();

        var refused = Assets.LoadBundle("another.bundle"u8);

        DestroyAll(bundles);
        Assert.Equal(ErrorCode.OutOfRange, refused.Error.Code);
    }

    [Fact]
    public void GivenAsManyLoadedBundlesAsThereCanBe_WhenOneIsDestroyed_ThenAnotherLoads()
    {
        WriteAssets(true, ("another.bundle/a.txt", "A"));
        var bundles = LoadAsManyAsThereCanBe();

        bundles[0].Destroy();

        var loaded = Assets.LoadBundle("another.bundle"u8);
        DestroyAll(bundles);
        Assert.False(loaded.IsError);
        _bundle = loaded.Value;
        Assert.Equal("A", TestBundle.ReadAsset("another.bundle/a.txt"u8));
    }

    [Fact]
    public void GivenAnAssetOfALoadedBundle_WhenItIsRead_ThenReadingStopsAtItsEnd()
    {
        WriteAssets(true, ("a.bundle/a.txt", "0123456789"), ("a.bundle/b.txt", "Next"));
        Load("a.bundle"u8);
        var asset = Assets.Open("a.bundle/a.txt"u8);
        var destination = new byte[8];

        Assert.Equal(10, asset.GetSize().Value);
        Assert.Equal(4, asset.Read(destination, 6).Value);
        Assert.Equal("6789\0\0\0\0", Encoding.UTF8.GetString(destination));
        Assert.Equal(0, asset.Read(destination, long.MaxValue).Value);
        asset.Close();
        Assert.Equal("Next", TestBundle.ReadAsset("a.bundle/b.txt"u8));
    }

    [Fact]
    public void GivenAnAssetOfALoadedBundle_WhenItIsReadBeforeItsStart_ThenItIsOutOfRange()
    {
        WriteAssets(true, ("a.bundle/a.txt", "0123456789"));
        Load("a.bundle"u8);
        var asset = Assets.Open("a.bundle/a.txt"u8);

        Assert.True(asset.IsOpen);
        Assert.Equal(ErrorCode.OutOfRange, asset.Read(new byte[8], -1).Error.Code);
    }

    [Fact]
    public void GivenAnAssetThatIsNotThere_WhenItIsOpened_ThenItIsNotOpenAndTheLogNamesItAsTheGameDoes()
    {
        WriteAssets(false, ("map.txt", "Cave"));

        var asset = Assets.Open("Missing.txt"u8);

        Assert.False(asset.IsOpen);
        Assert.Equal(ErrorCode.FileMissing, asset.Read(new byte[8], 0).Error.Code);
        Assert.Contains("'Missing.txt'", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnOpenAsset_WhenItsBundleIsDestroyedAndLoadedAgain_ThenItCannotBeRead()
    {
        WriteAssets(true, ("a.bundle/a.txt", "0123456789"));
        Load("a.bundle"u8);
        var asset = Assets.Open("a.bundle/a.txt"u8);

        _bundle.Destroy();
        Load("a.bundle"u8);

        Assert.Equal(ErrorCode.Destroyed, asset.Read(new byte[8], 0).Error.Code);
    }

    [Fact]
    public void GivenAnOpenAssetOfADestroyedBundle_WhenAllOfItIsRead_ThenItIsAnErrorAndNoMemoryIsKept()
    {
        WriteAssets(true, ("a.bundle/a.txt", "0123456789"));
        Load("a.bundle"u8);
        var asset = Assets.Open("a.bundle/a.txt"u8);
        _bundle.Destroy();
        var before = Memory.Allocator.AllocatedBytes;

        var read = asset.ReadAll(Memory.Allocator, out var block);

        Assert.Equal(ErrorCode.FileUnreadable, read.Error.Code);
        Assert.True(block.IsEmpty);
        Assert.Equal(before, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void GivenACookedAsset_WhenItIsLookedForManyTimes_ThenNoFileStaysOpen()
    {
        WriteAssets(false, ("map.txt", "Cave"));
        var before = CountOpenFiles();

        for (var i = 0; i < ManyTimes; i++)
        {
            Assert.True(Assets.Exists("map.txt"u8));
        }

        Assert.InRange(CountOpenFiles() - before, int.MinValue, ManyTimes / 2);
    }

    [Fact]
    public void GivenACookedAsset_WhenItIsOpenedAndClosedManyTimes_ThenNoFileStaysOpen()
    {
        WriteAssets(false, ("map.txt", "Cave"));
        var before = CountOpenFiles();

        for (var i = 0; i < ManyTimes; i++)
        {
            Assets.Open("map.txt"u8).Close();
        }

        Assert.InRange(CountOpenFiles() - before, int.MinValue, ManyTimes / 2);
    }

    [Fact]
    public void GivenADamagedBundle_WhenItIsLoaded_ThenItIsAnErrorAndHasNoAssets()
    {
        WriteAssets(true, ("a.bundle/a.txt", "First"));
        var path = Path.Combine(BundlesFolder, "a.bundle");
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..^1]);

        Assert.Equal(ErrorCode.FileDamaged, Assets.LoadBundle("a.bundle"u8).Error.Code);
        Assert.False(Assets.Exists("a.bundle/a.txt"u8));
    }

    [Fact]
    public void GivenABundleThatWasNeverLoaded_WhenItIsDestroyed_ThenItIsNotAlive()
    {
        var bundle = default(AssetBundle);

        bundle.Destroy();

        Assert.False(bundle.IsAlive);
    }

    private static int CountOpenFiles()
    {
        if (TargetPlatform.IsWindows)
        {
            using var process = SystemProcess.GetCurrentProcess();
            return process.HandleCount;
        }

        return Directory.GetFileSystemEntries("/dev/fd").Length;
    }

    private static string GetBundlePath(string assetPath)
    {
        return assetPath[..(assetPath.IndexOf(".bundle/", StringComparison.Ordinal) + ".bundle".Length)];
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    private static void DestroyAll(ReadOnlySpan<AssetBundle> bundles)
    {
        foreach (var bundle in bundles)
        {
            bundle.Destroy();
        }
    }

    private AssetBundle[] LoadAsManyAsThereCanBe()
    {
        var bundles = new AssetBundle[Assets.MaximumLoadedBundleCount];
        for (var i = 0; i < bundles.Length; i++)
        {
            WriteAssets(true, ($"{i}.bundle/a.txt", "A"));
            Load(Encoding.UTF8.GetBytes($"{i}.bundle"));
            bundles[i] = _bundle;
        }

        return bundles;
    }

    private void Load(ReadOnlySpan<byte> path)
    {
        var loaded = Assets.LoadBundle(path);
        Assert.False(loaded.IsError, Utf8Strings.ToString(loaded.Error));
        _bundle = loaded.Value;
    }

    private void WriteAssets(bool isPublished, params (string Path, string Text)[] assets)
    {
        if (isPublished)
        {
            var start = 0;
            while (start < assets.Length)
            {
                var bundlePath = GetBundlePath(assets[start].Path);
                var end = start + 1;
                while (end < assets.Length && GetBundlePath(assets[end].Path) == bundlePath)
                {
                    end++;
                }

                var path = Path.Combine(BundlesFolder, bundlePath);
                _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, TestBundle.Create(assets[start..end]));
                start = end;
            }

            return;
        }

        foreach (var (assetPath, text) in assets)
        {
            var path = Path.Combine(_cookedFolder, assetPath);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        File.WriteAllText(CookedAssetsFile, _cookedFolder + Path.DirectorySeparatorChar);
    }
}
