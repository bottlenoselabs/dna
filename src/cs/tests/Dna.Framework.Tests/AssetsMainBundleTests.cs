// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AssetsMainBundleTests : IDisposable
{
    private const int HeaderBytes = TestBundle.HeaderBytes;
    private const int EntryBytes = TestBundle.EntryBytes;

    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly string _cookedAssets = File.ReadAllText(CookedAssetsFile);
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-bundle-" + Guid.NewGuid().ToString("N") + ".bundle");

    public AssetsMainBundleTests()
    {
        LogMessages.Capture();
        File.Delete(CookedAssetsFile);
    }

    public void Dispose()
    {
        Assets.CloseMainBundle();
        LogMessages.Release();
        File.Delete(_path);
        File.WriteAllText(CookedAssetsFile, _cookedAssets);
    }

    [Fact]
    public void WhenABundleIsOpened_ThenEachOfItsAssetsCanBeRead()
    {
        WriteBundle(("a.txt", "First"), ("text/b.txt", "Second"), ("text/empty.txt", string.Empty), ("z.txt", "Last"));

        Assert.False(Open().IsError);

        Assert.Equal("First", TestBundle.ReadAsset("a.txt"u8));
        Assert.Equal("Second", TestBundle.ReadAsset("text/b.txt"u8));
        Assert.Equal(string.Empty, TestBundle.ReadAsset("text/empty.txt"u8));
        Assert.Equal("Last", TestBundle.ReadAsset("z.txt"u8));
    }

    [Fact]
    public void WhenABundleIsOpened_ThenOnlyItsListIsRead()
    {
        const int assetBytes = 100_000;
        WriteBundle(("a.txt", new string('a', assetBytes)));
        Assert.False(Open().IsError);
        Assets.CloseMainBundle();
        var before = Memory.Allocator.AllocatedBytes;

        Assert.False(Open().IsError);

        Assert.InRange(Memory.Allocator.AllocatedBytes - before, 1, assetBytes - 1);
    }

    [Fact]
    public void WhenAnAssetIsReadInUpperOrLowerCase_ThenItIsTheSame()
    {
        WriteBundle(("text/grass.txt", "Green"));
        Assert.False(Open().IsError);

        Assert.Equal("Green", TestBundle.ReadAsset("text/grass.txt"u8));
        Assert.Equal("Green", TestBundle.ReadAsset("Text/GRASS.txt"u8));
    }

    [Fact]
    public void GivenMusicInTheMainBundle_WhenItIsRead_ThenItsSamplesAreItsOwn()
    {
        WriteBundle(("a.txt", "Before"), ("cave.music", "\u0001\0\0\0\u0002\0\0\0abcd"), ("z.txt", "After"));
        Assert.False(Open().IsError);

        var music = MusicFile.Open("cave.music"u8).Value;

        var samples = new short[1];
        Assert.Equal(2, music.SampleCount);
        Assert.True(music.TryRead(1, samples));
        Assert.Equal((short)(('d' << 8) | 'c'), samples[0]);
        Assert.False(music.TryRead(2, samples));
        music.Close();
    }

    [Fact]
    public void GivenAnOpenAsset_WhenItIsRead_ThenReadingStopsAtItsEnd()
    {
        WriteBundle(("a.txt", "0123456789"), ("b.txt", "Next"));
        Assert.False(Open().IsError);
        var asset = Assets.Open("A.txt"u8);
        var destination = new byte[8];

        Assert.Equal(10, asset.GetSize().Value);
        Assert.Equal(4, asset.Read(destination, 6).Value);
        Assert.Equal("6789\0\0\0\0", Encoding.UTF8.GetString(destination));
        Assert.Equal(0, asset.Read(destination, 10).Value);
        Assert.Equal(0, asset.Read(destination, long.MaxValue).Value);
    }

    [Fact]
    public void GivenAnOpenAsset_WhenItIsReadBeforeItsStart_ThenItIsOutOfRange()
    {
        WriteBundle(("a.txt", "0123456789"), ("b.txt", "Next"));
        Assert.False(Open().IsError);
        var asset = Assets.Open("A.txt"u8);
        var destination = new byte[8];

        Assert.Equal(ErrorCode.OutOfRange, asset.Read(destination, -1).Error.Code);
    }

    [Fact]
    public void GivenTwoAssets_WhenOneIsClosed_ThenTheOtherCanBeRead()
    {
        WriteBundle(("a.txt", "First"), ("b.txt", "Second"));
        Assert.False(Open().IsError);

        Assets.Open("A.txt"u8).Close();

        Assert.Equal("Second", TestBundle.ReadAsset("b.txt"u8));
    }

    [Fact]
    public void GivenAnAssetThatIsNotInTheBundle_WhenItIsLookedFor_ThenItIsMissing()
    {
        WriteBundle(("b.txt", "1"));
        Assert.False(Open().IsError);

        Assert.False(Assets.Exists("A.txt"u8));
        Assert.False(Assets.Exists("B.tx"u8));
        Assert.False(Assets.Exists("C.txt"u8));
        Assert.True(Assets.Exists("B.txt"u8));
        Assert.Equal(ErrorCode.FileMissing, Assets.Open("A.txt"u8).GetSize().Error.Code);
    }

    [Fact]
    public void GivenAPathOutsideTheAssets_WhenItIsOpened_ThenItIsNotParsed()
    {
        WriteBundle(("b.txt", "1"));
        Assert.False(Open().IsError);

        Assert.Equal(ErrorCode.NotParsed, Assets.Open("../B.txt"u8).GetSize().Error.Code);
    }

    [Fact]
    public void GivenAGameWithoutABundle_WhenTheBundleIsOpened_ThenItIsNoErrorAndHasNoAssets()
    {
        Assert.False(Open().IsError);

        Assert.Equal(ErrorCode.FileMissing, Assets.Open("A.txt"u8).GetSize().Error.Code);
        Assert.Contains("assets.bundle, isn't open", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAClosedBundle_WhenItIsOpenedAgain_ThenItsAssetCanBeRead()
    {
        WriteBundle(("a.txt", "First"));
        Assert.False(Open().IsError);
        Assets.CloseMainBundle();
        Assert.False(Assets.Exists("A.txt"u8));

        Assert.False(Open().IsError);

        Assert.Equal("First", TestBundle.ReadAsset("a.txt"u8));
    }

    [Fact]
    public void GivenABundleOfAnotherVersion_WhenItIsOpened_ThenItIsTheWrongVersion()
    {
        var bundle = WriteBundle(("a.txt", "First"));
        BinaryPrimitives.WriteInt32LittleEndian(bundle, 2);
        File.WriteAllBytes(_path, bundle);

        Assert.Equal(ErrorCode.WrongVersion, Open().Error.Code);
        Assert.False(Assets.Exists("A.txt"u8));
    }

    [Theory]
    [InlineData(4, -1)]
    [InlineData(4, 1000)]
    [InlineData(4, int.MaxValue)]
    [InlineData(8, -1)]
    [InlineData(8, 1000)]
    [InlineData(HeaderBytes, 0)]
    [InlineData(HeaderBytes, 1000)]
    [InlineData(HeaderBytes + 4, -1)]
    [InlineData(HeaderBytes + 8, 1000)]
    [InlineData(HeaderBytes + 12, -1)]
    [InlineData(HeaderBytes + 16, -1)]
    [InlineData(HeaderBytes + 16, 1)]
    [InlineData(HeaderBytes + 20, 0)]
    [InlineData(HeaderBytes + 20, -1)]
    [InlineData(HeaderBytes + 20, 1000)]
    public void GivenABundleWithAListThatPointsOutsideIt_WhenItIsOpened_ThenItIsDamaged(int start, int value)
    {
        var bundle = WriteBundle(("a.txt", "First"));
        BinaryPrimitives.WriteInt32LittleEndian(bundle.AsSpan(start), value);
        File.WriteAllBytes(_path, bundle);

        Assert.Equal(ErrorCode.FileDamaged, Open().Error.Code);
        Assert.False(Assets.Exists("A.txt"u8));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(HeaderBytes - 1)]
    [InlineData(HeaderBytes + EntryBytes)]
    [InlineData(HeaderBytes + EntryBytes + 6)]
    public void GivenABundleThatWasCutOff_WhenItIsOpened_ThenItIsDamaged(int length)
    {
        var bundle = WriteBundle(("a.txt", "First"));
        File.WriteAllBytes(_path, bundle[..length]);

        Assert.Equal(ErrorCode.FileDamaged, Open().Error.Code);
    }

    private Result Open()
    {
        return Assets.OpenMainBundle(FileFolder.System, Encoding.UTF8.GetBytes(_path));
    }

    private byte[] WriteBundle(params (string Path, string Text)[] assets)
    {
        var bundle = TestBundle.Create(assets);
        File.WriteAllBytes(_path, bundle);
        return bundle;
    }
}
