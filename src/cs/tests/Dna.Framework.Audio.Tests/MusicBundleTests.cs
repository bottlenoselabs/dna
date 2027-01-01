// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MusicBundleTests : IDisposable
{
    private const string CookedMusic = "\u0001\0\0\0\u0002\0\0\0abcd";

    private static readonly string BundlesFolder = Path.Combine(AppContext.BaseDirectory, "assets");

    private readonly TestCookedAssetsFile _cookedAssetsFile = new(null);
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-bundle-" + Guid.NewGuid().ToString("N") + ".bundle");

    public void Dispose()
    {
        Assets.CloseMainBundle();
        _cookedAssetsFile.Dispose();
        DotNetFile.Delete(_path);
        if (Directory.Exists(BundlesFolder))
        {
            Directory.Delete(BundlesFolder, true);
        }
    }

    [Fact]
    public void GivenMusicInTheMainBundle_WhenItIsRead_ThenItsSamplesAreItsOwn()
    {
        DotNetFile.WriteAllBytes(_path, TestBundle.Create(("a.txt", "Before"), ("cave.music", CookedMusic), ("z.txt", "After")));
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
        DotNetFile.WriteAllBytes(Path.Combine(BundlesFolder, "cave.bundle"), TestBundle.Create(("cave.bundle/cave.music", CookedMusic)));
        var bundle = Assets.LoadBundle("cave.bundle"u8).Value;

        var opened = MusicFile.Open("cave.bundle/cave.music"u8);

        bundle.Destroy();
        Assert.Equal(ErrorCode.NotSupported, opened.Error.Code);
    }
}
