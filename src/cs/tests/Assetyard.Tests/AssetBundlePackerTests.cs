// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class AssetBundlePackerTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    private string CookedFolder => Path.Combine(_folder.FullName, "assets", "cooked");

    private string OutputFolder => Path.Combine(_folder.FullName, "Out");

    private string BundlePath => Path.Combine(OutputFolder, "assets.bundle");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAGameIsPacked_ThenItsBundleHasEachAssetSortedByItsPathsBytes()
    {
        WriteCooked("b.txt", "Second");
        WriteCooked("Text/Empty.txt", string.Empty);
        WriteCooked("Text/日本.txt", "Last of Text");
        WriteCooked("C.txt", "First");
        WriteCooked(CookedAssetList.GetFileName(GpuApi.None), "The list of assets isn't one.");
        WriteCooked("Text/" + CookedAssetList.GetFileName(GpuApi.None), "One of the game's own.");
        WriteCooked("dna/" + CookedAssetList.GetFileName(GpuApi.None), "Nor is the list of DNA's own.");

        Assert.Equal(CommandLine.Success, Pack());

        (string Path, string Text)[] expected =
        [
            ("C.txt", "First"),
            ("Text/.none.assets", "One of the game's own."),
            ("Text/Empty.txt", string.Empty),
            ("Text/日本.txt", "Last of Text"),
            ("b.txt", "Second")
        ];
        Assert.Equal(expected, ReadBundle(BundlePath));
    }

    [Fact]
    public void WhenAGameIsPackedWithoutMusic_ThenOnlyItsMusicIsLeftOut()
    {
        WriteCooked("music/cave.music", "Music");
        WriteCooked("music/notes.txt", "Notes");
        WriteCooked("sounds/shot.sound", "Shot");
        Assert.Equal(CommandLine.Success, Pack());
        Assert.Equal(3, ReadBundle(BundlePath).Length);

        Assert.Equal(CommandLine.Success, CommandLine.Run(["pack", _folder.FullName, "--output", OutputFolder, "--gpu-api", "None", "--without-music"]));

        Assert.Equal([("music/notes.txt", "Notes"), ("sounds/shot.sound", "Shot")], ReadBundle(BundlePath));
    }

    [Fact]
    public void GivenABundle_WhenTheGameIsPackedAgain_ThenNothingIsLeftOfTheBundleBefore()
    {
        WriteCooked("Long.txt", new string('a', 1000));
        Assert.Equal(CommandLine.Success, Pack());
        File.Delete(Path.Combine(CookedFolder, "Long.txt"));
        WriteCooked("Short.txt", "1");

        Assert.Equal(CommandLine.Success, Pack());

        Assert.Equal([("Short.txt", "1")], ReadBundle(BundlePath));
        Assert.True(new FileInfo(BundlePath).Length < 100);
    }

    [Fact]
    public void GivenFoldersWhoseNamesEndWithBundle_WhenTheGameIsPacked_ThenEachIsABundleOfItsOwn()
    {
        WriteCooked("a.txt", "Main");
        WriteCooked("file.bundle", "A file isn't a folder");
        WriteCooked("levels/cave.bundle/map.txt", "Cave");
        WriteCooked("levels/cave.bundle/inner.bundle/b.txt", "In the cave's bundle");
        WriteCooked("levels/forest.bundle/map.txt", "Forest");

        Assert.Equal(CommandLine.Success, Pack());

        Assert.Equal([("a.txt", "Main"), ("file.bundle", "A file isn't a folder")], ReadBundle(BundlePath));
        (string Path, string Text)[] expected =
        [
            ("levels/cave.bundle/inner.bundle/b.txt", "In the cave's bundle"),
            ("levels/cave.bundle/map.txt", "Cave")
        ];
        Assert.Equal(expected, ReadBundle(Path.Combine(OutputFolder, "assets", "levels", "cave.bundle")));
        Assert.Equal([("levels/forest.bundle/map.txt", "Forest")], ReadBundle(Path.Combine(OutputFolder, "assets", "levels", "forest.bundle")));
        Assert.Equal(3, Directory.GetFiles(OutputFolder, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public void GivenShadersCookedForTwoApis_WhenTheGameIsPacked_ThenItsBundleHasOnlyThoseOfItsOwn()
    {
        WriteCooked("shaders/none/cube.shader", "None");
        WriteCooked("shaders/metal/cube.shader", "Metal");
        WriteCooked("shaders/metal/notes.txt", "Not a shader");
        WriteCooked(CookedAssetList.GetFileName(GpuApi.Metal), "Metal's list");

        Assert.Equal(CommandLine.Success, Pack());

        Assert.Equal([("shaders/metal/notes.txt", "Not a shader"), ("shaders/none/cube.shader", "None")], ReadBundle(BundlePath));
    }

    [Fact]
    public void GivenAGameCookedForAnotherApi_WhenItIsPacked_ThenItFailsWithoutABundle()
    {
        WriteCooked("a.txt", "1");
        File.Move(Path.Combine(CookedFolder, CookedAssetList.GetFileName(GpuApi.None)), Path.Combine(CookedFolder, CookedAssetList.GetFileName(GpuApi.Metal)));

        Assert.Equal(CommandLine.Failure, Pack());
        Assert.False(File.Exists(BundlePath));
    }

    [Fact]
    public void GivenAGameWithoutCookedAssets_WhenItIsPacked_ThenItFailsWithoutABundle()
    {
        Assert.Equal(CommandLine.Failure, Pack());
        Assert.False(File.Exists(BundlePath));
    }

    [Fact]
    public void WhenPackIsRunWithoutAnOutputFolder_ThenThatIsMisuse()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["pack", _folder.FullName]));
    }

    [Fact]
    public void WhenCookIsRunWithAnOutputFolder_ThenThatIsMisuse()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["cook", _folder.FullName, "--output", OutputFolder]));
    }

    [Fact]
    public void WhenPackIsRunWithAShaderCompiler_ThenThatIsMisuse()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run(["pack", _folder.FullName, "--output", OutputFolder, "--slangc", "slangc"]));
    }

    private int Pack()
    {
        return CommandLine.Run(["pack", _folder.FullName, "--output", OutputFolder, "--gpu-api", "None"]);
    }

    private void WriteCooked(string path, string text)
    {
        var cookedPath = Path.Combine(CookedFolder, path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
        File.WriteAllText(cookedPath, text);
        File.WriteAllText(Path.Combine(CookedFolder, CookedAssetList.GetFileName(GpuApi.None)), string.Empty);
    }

    private (string Path, string Text)[] ReadBundle(string bundlePath)
    {
        const int headerBytes = 16;
        const int entryBytes = 24;
        ReadOnlySpan<byte> bundle = File.ReadAllBytes(bundlePath);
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
