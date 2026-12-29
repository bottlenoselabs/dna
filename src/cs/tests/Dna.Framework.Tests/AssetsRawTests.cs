// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AssetsRawTests : IDisposable
{
    private static readonly string CookedAssetsFile = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly string _cookedAssets = File.ReadAllText(CookedAssetsFile);
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("dna-raw-");

    public AssetsRawTests()
    {
        LogMessages.Capture();
    }

    private string RawFile => Path.Combine(_folder.FullName, "raw", "map.json");

    public void Dispose()
    {
        LogMessages.Release();
        File.WriteAllText(CookedAssetsFile, _cookedAssets);
        _folder.Delete(true);
    }

    [Theory]
    [InlineData("shaders/triangle.slang")]
    [InlineData("Shaders/Triangle.slang")]
    public void GivenABuiltGame_WhenARawAssetIsOpened_ThenItIsOpenWhateverTheCapitals(string path)
    {
        Assert.True(Assets.HasRaw());

        var reader = Assets.OpenRaw(Encoding.UTF8.GetBytes(path));

        Assert.True(reader.IsOpen);
        reader.Close();
    }

    [Fact]
    public void WhenARawAssetsPathLeavesItsFolder_ThenItIsNotOpened()
    {
        var reader = Assets.OpenRaw("../cooked/triangle.slang"u8);

        Assert.False(reader.IsOpen);
        Assert.Equal(ErrorCode.NotParsed, reader.GetSize().Error.Code);
    }

    [Fact]
    public void GivenARawAssetThatIsNotThere_WhenItIsOpened_ThenTheLogNamesItAsTheGameDoes()
    {
        var reader = Assets.OpenRaw("maps/missing.json"u8);

        Assert.Equal(ErrorCode.FileMissing, reader.GetSize().Error.Code);
        Assert.Contains("'maps/missing.json'", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABuiltGame_WhenARawAssetIsReplaced_ThenItsFileHasTheNewBytes()
    {
        UseARawAsset("Old");

        Assert.False(Assets.ReplaceRaw("Map.json"u8, "New"u8).IsError);

        Assert.Equal("New", File.ReadAllText(RawFile));
    }

    [Fact]
    public void WhenAReplacedRawAssetsPathLeavesItsFolder_ThenItIsNotParsed()
    {
        UseARawAsset("Old");

        Assert.Equal(ErrorCode.NotParsed, Assets.ReplaceRaw("../raw/map.json"u8, "New"u8).Error.Code);

        Assert.Equal("Old", File.ReadAllText(RawFile));
    }

    [Fact]
    public void GivenAFolderThatIsNotThere_WhenARawAssetInItIsReplaced_ThenTheErrorNamesItAsTheGameDoes()
    {
        UseARawAsset("Old");

        var error = Assets.ReplaceRaw("missing/map.json"u8, "New"u8).Error;

        Assert.Equal(ErrorCode.FileUnwritable, error.Code);
        Assert.Contains("'missing/map.json'", Utf8Strings.ToString(error), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPathWithNoRoomForTheFileBeingWritten_WhenARawAssetIsReplaced_ThenItIsOutOfRange()
    {
        const int systemPathBytes = Files.MaximumPathLength - 6;
        UseARawAsset("Old");
        var rawFolderBytes = Encoding.UTF8.GetByteCount(Path.Combine(_folder.FullName, "raw")) + 1;
        var path = Encoding.UTF8.GetBytes(new string('a', systemPathBytes - rawFolderBytes));

        Assert.Equal(ErrorCode.OutOfRange, Assets.ReplaceRaw(path, "New"u8).Error.Code);
    }

    [Fact]
    public void GivenAPublishedGame_WhenARawAssetIsUsed_ThenItIsMissing()
    {
        File.Delete(CookedAssetsFile);

        Assert.False(Assets.HasRaw());
        Assert.Equal(ErrorCode.FileMissing, Assets.OpenRaw("shaders/triangle.slang"u8).GetSize().Error.Code);
        Assert.Equal(ErrorCode.FileMissing, Assets.ReplaceRaw("shaders/triangle.slang"u8, "New"u8).Error.Code);
    }

    private void UseARawAsset(string text)
    {
        var cooked = _folder.CreateSubdirectory("cooked");
        _ = _folder.CreateSubdirectory("raw");
        File.WriteAllText(RawFile, text);
        File.WriteAllText(CookedAssetsFile, cooked.FullName + Path.DirectorySeparatorChar);
    }
}
