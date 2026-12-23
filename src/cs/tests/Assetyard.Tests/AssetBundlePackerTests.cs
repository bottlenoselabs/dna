// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class AssetBundlePackerTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    private string CookedFolder => Path.Combine(_folder.FullName, "Assets", "Cooked", "None");

    private string BundlePath => Path.Combine(_folder.FullName, "Out", "Assets.bundle");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void ABundleHasEachAssetSortedByItsPathsBytes()
    {
        WriteCooked("b.txt", "Second");
        WriteCooked("Text/Empty.txt", string.Empty);
        WriteCooked("Text/日本.txt", "Last of Text");
        WriteCooked("C.txt", "First");
        WriteCooked(CookedAssetList.FileName, "The list of assets isn't one.");

        Assert.Equal(CommandLine.Success, Pack());

        (string Path, string Text)[] expected =
        [
            ("C.txt", "First"),
            ("Text/Empty.txt", string.Empty),
            ("Text/日本.txt", "Last of Text"),
            ("b.txt", "Second")
        ];
        Assert.Equal(expected, ReadBundle());
    }

    [Fact]
    public void PackingAgainLeavesNothingOfTheBundleBefore()
    {
        WriteCooked("Long.txt", new string('a', 1000));
        Assert.Equal(CommandLine.Success, Pack());
        File.Delete(Path.Combine(CookedFolder, "Long.txt"));
        WriteCooked("Short.txt", "1");

        Assert.Equal(CommandLine.Success, Pack());

        Assert.Equal([("Short.txt", "1")], ReadBundle());
        Assert.True(new FileInfo(BundlePath).Length < 100);
    }

    [Fact]
    public void AGameWithoutCookedAssetsCantBePacked()
    {
        Assert.Equal(CommandLine.Failure, Pack());
        Assert.False(File.Exists(BundlePath));
    }

    [Fact]
    public void OnlyPackTakesABundleAndItNeedsOne()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["pack", _folder.FullName]));
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["cook", _folder.FullName, "--bundle", BundlePath]));
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["pack", _folder.FullName, "--bundle", BundlePath, "--slangc", "slangc"]));
    }

    private int Pack()
    {
        return CommandLine.Run(["pack", _folder.FullName, "--bundle", BundlePath, "--gpu-api", "None"]);
    }

    private void WriteCooked(string path, string text)
    {
        var cookedPath = Path.Combine(CookedFolder, path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
        File.WriteAllText(cookedPath, text);
    }

    private (string Path, string Text)[] ReadBundle()
    {
        const int headerBytes = 16;
        const int entryBytes = 24;
        ReadOnlySpan<byte> bundle = File.ReadAllBytes(BundlePath);
        Assert.Equal(AssetBundlePacker.Version, BinaryPrimitives.ReadInt32LittleEndian(bundle));
        var assets = new (string Path, string Text)[BinaryPrimitives.ReadInt32LittleEndian(bundle[4..])];
        var paths = bundle.Slice(headerBytes + (entryBytes * assets.Length), BinaryPrimitives.ReadInt32LittleEndian(bundle[8..]));
        for (var i = 0; i < assets.Length; i++)
        {
            var entry = bundle.Slice(headerBytes + (entryBytes * i), entryBytes);
            var start = (int)BinaryPrimitives.ReadInt64LittleEndian(entry);
            var size = (int)BinaryPrimitives.ReadInt64LittleEndian(entry[8..]);
            var pathStart = BinaryPrimitives.ReadInt32LittleEndian(entry[16..]);
            var pathBytes = BinaryPrimitives.ReadInt32LittleEndian(entry[20..]);
            assets[i] = (Encoding.UTF8.GetString(paths.Slice(pathStart, pathBytes)), Encoding.UTF8.GetString(bundle.Slice(start, size)));
        }

        return assets;
    }
}
