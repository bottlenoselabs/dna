// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MusicBundleTests : IDisposable
{
    private const string CookedMusic = "\u0001\0\0\0\u0002\0\0\0abcd";

    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");
    private static readonly string BundlesFolder = Path.Combine(AppContext.BaseDirectory, "assets");

    private readonly string _cookedAssets = System.IO.File.ReadAllText(CookedAssetsFile);
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-bundle-" + Guid.NewGuid().ToString("N") + ".bundle");

    public MusicBundleTests()
    {
        System.IO.File.Delete(CookedAssetsFile);
    }

    public void Dispose()
    {
        Assets.CloseMainBundle();
        System.IO.File.Delete(_path);
        System.IO.File.WriteAllText(CookedAssetsFile, _cookedAssets);
        if (Directory.Exists(BundlesFolder))
        {
            Directory.Delete(BundlesFolder, true);
        }
    }

    [Fact]
    public void GivenMusicInTheMainBundle_WhenItIsRead_ThenItsSamplesAreItsOwn()
    {
        System.IO.File.WriteAllBytes(_path, TestBundle.Create(("a.txt", "Before"), ("cave.music", CookedMusic), ("z.txt", "After")));
        Assert.False(Assets.OpenMainBundle(FileFolder.System, Encoding.UTF8.GetBytes(_path)).IsError);

        var music = MusicFile.Open("cave.music"u8).Value;

        var samples = new short[1];
        Assert.Equal(2, music.SampleCount);
        Assert.True(music.TryRead(1, samples));
        Assert.Equal((short)(('d' << 8) | 'c'), samples[0]);
        Assert.False(music.TryRead(2, samples));
        music.Close();
    }

    [Fact]
    public void GivenMusicInALoadedBundle_WhenItIsOpened_ThenItIsNotSupported()
    {
        _ = Directory.CreateDirectory(BundlesFolder);
        System.IO.File.WriteAllBytes(Path.Combine(BundlesFolder, "cave.bundle"), TestBundle.Create(("cave.bundle/cave.music", CookedMusic)));
        var bundle = Assets.LoadBundle("cave.bundle"u8).Value;

        var opened = MusicFile.Open("cave.bundle/cave.music"u8);

        bundle.Destroy();
        Assert.Equal(ErrorCode.NotSupported, opened.Error.Code);
    }
}
