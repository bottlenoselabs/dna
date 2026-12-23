// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class FilesMainBundleTests : IDisposable
{
    private const int HeaderBytes = 16;
    private const int EntryBytes = 24;

    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-bundle-" + Guid.NewGuid().ToString("N") + ".bundle");

    public FilesMainBundleTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Files.CloseMainBundle();
        LogMessages.Release();
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void EachAssetIsReadFromTheBundle()
    {
        WriteBundle(("a.txt", "First"), ("text/b.txt", "Second"), ("text/empty.txt", string.Empty), ("z.txt", "Last"));

        Assert.False(Open().IsError);

        Assert.Equal("First", ReadAsset("a.txt"u8));
        Assert.Equal("Second", ReadAsset("text/b.txt"u8));
        Assert.Equal(string.Empty, ReadAsset("text/empty.txt"u8));
        Assert.Equal("Last", ReadAsset("z.txt"u8));
    }

    [Fact]
    public void AnAssetsPathIsTheSameInUpperAndLowerCase()
    {
        WriteBundle(("text/grass.txt", "Green"));
        Assert.False(Open().IsError);

        Assert.Equal("Green", ReadAsset("text/grass.txt"u8));
        Assert.Equal("Green", ReadAsset("Text/GRASS.txt"u8));
    }

    [Fact]
    public void ReadingAnAssetStopsAtItsEnd()
    {
        WriteBundle(("a.txt", "0123456789"), ("b.txt", "Next"));
        Assert.False(Open().IsError);
        var asset = Files.Open(FileFolder.Assets, "A.txt"u8);
        var destination = new byte[8];

        Assert.Equal(10, asset.GetSize().Value);
        Assert.Equal(4, asset.Read(destination, 6).Value);
        Assert.Equal("6789\0\0\0\0", Encoding.UTF8.GetString(destination));
        Assert.Equal(0, asset.Read(destination, 10).Value);
        Assert.Equal(0, asset.Read(destination, long.MaxValue).Value);
        Assert.Equal(ErrorCode.OutOfRange, asset.Read(destination, -1).Error.Code);
    }

    [Fact]
    public void ClosingAnAssetLeavesTheOthersOpen()
    {
        WriteBundle(("a.txt", "First"), ("b.txt", "Second"));
        Assert.False(Open().IsError);

        Files.Open(FileFolder.Assets, "A.txt"u8).Close();

        Assert.Equal("Second", ReadAsset("b.txt"u8));
    }

    [Fact]
    public void AnAssetThatIsntInTheBundleIsMissing()
    {
        WriteBundle(("b.txt", "1"));
        Assert.False(Open().IsError);

        Assert.False(Files.Exists(FileFolder.Assets, "A.txt"u8));
        Assert.False(Files.Exists(FileFolder.Assets, "B.tx"u8));
        Assert.False(Files.Exists(FileFolder.Assets, "C.txt"u8));
        Assert.True(Files.Exists(FileFolder.Assets, "B.txt"u8));
        Assert.Equal(ErrorCode.FileMissing, Files.Open(FileFolder.Assets, "A.txt"u8).GetSize().Error.Code);
        Assert.Equal(ErrorCode.NotParsed, Files.Open(FileFolder.Assets, "../B.txt"u8).GetSize().Error.Code);
    }

    [Fact]
    public void AGameWithoutABundleStartsAndHasNoAssets()
    {
        Assert.False(Open().IsError);

        Assert.Equal(ErrorCode.FileMissing, Files.Open(FileFolder.Assets, "A.txt"u8).GetSize().Error.Code);
    }

    [Fact]
    public void AClosedBundleCanBeOpenedAgain()
    {
        WriteBundle(("a.txt", "First"));
        Assert.False(Open().IsError);
        Files.CloseMainBundle();
        Assert.False(Files.Exists(FileFolder.Assets, "A.txt"u8));

        Assert.False(Open().IsError);

        Assert.Equal("First", ReadAsset("a.txt"u8));
    }

    [Fact]
    public void ABundleOfAnotherVersionIsntOpened()
    {
        var bundle = WriteBundle(("a.txt", "First"));
        BitConverter.TryWriteBytes(bundle, 2);
        System.IO.File.WriteAllBytes(_path, bundle);

        Assert.Equal(ErrorCode.WrongVersion, Open().Error.Code);
        Assert.False(Files.Exists(FileFolder.Assets, "A.txt"u8));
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
    public void ABundleWithAListThatPointsOutsideItIsDamaged(int start, int value)
    {
        var bundle = WriteBundle(("a.txt", "First"));
        BitConverter.TryWriteBytes(bundle.AsSpan(start), value);
        System.IO.File.WriteAllBytes(_path, bundle);

        Assert.Equal(ErrorCode.FileDamaged, Open().Error.Code);
        Assert.False(Files.Exists(FileFolder.Assets, "A.txt"u8));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(HeaderBytes - 1)]
    [InlineData(HeaderBytes + EntryBytes)]
    [InlineData(HeaderBytes + EntryBytes + 6)]
    public void ABundleThatWasCutOffIsDamaged(int length)
    {
        var bundle = WriteBundle(("a.txt", "First"));
        System.IO.File.WriteAllBytes(_path, bundle[..length]);

        Assert.Equal(ErrorCode.FileDamaged, Open().Error.Code);
    }

    private static string ReadAsset(ReadOnlySpan<byte> path)
    {
        var asset = Files.Open(FileFolder.Assets, path);
        var read = asset.ReadAll(Memory.Allocator, out var block);
        asset.Close();
        Assert.False(read.IsError);
        var text = Encoding.UTF8.GetString(block.Bytes);
        if (!block.IsEmpty)
        {
            Memory.Allocator.Free(block);
        }

        return text;
    }

    private Result Open()
    {
        return Files.OpenMainBundle(FileFolder.System, Encoding.UTF8.GetBytes(_path));
    }

    private byte[] WriteBundle(params (string Path, string Text)[] assets)
    {
        var paths = assets.Select(asset => Encoding.UTF8.GetBytes(asset.Path)).ToArray();
        var texts = assets.Select(asset => Encoding.UTF8.GetBytes(asset.Text)).ToArray();
        var pathsBytes = paths.Sum(path => path.Length);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(1);
        writer.Write(assets.Length);
        writer.Write(pathsBytes);
        writer.Write(0);
        var pathStart = 0;
        var start = (long)HeaderBytes + (EntryBytes * assets.Length) + pathsBytes;
        for (var i = 0; i < assets.Length; i++)
        {
            writer.Write(start);
            writer.Write((long)texts[i].Length);
            writer.Write(pathStart);
            writer.Write(paths[i].Length);
            start += texts[i].Length;
            pathStart += paths[i].Length;
        }

        foreach (var bytes in paths.Concat(texts))
        {
            writer.Write(bytes);
        }

        var bundle = stream.ToArray();
        System.IO.File.WriteAllBytes(_path, bundle);
        return bundle;
    }
}
