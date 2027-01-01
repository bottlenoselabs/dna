// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AssetsRawTests : IDisposable
{
    private readonly TestCookedAssetsFile _cookedAssetsFile = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-raw-" + Guid.NewGuid().ToString("N"));

    public AssetsRawTests()
    {
        _ = Directory.CreateDirectory(_folder);
        LogMessages.Capture();
    }

    private string RawFile => Path.Combine(_folder, "raw", "map.json");

    public void Dispose()
    {
        LogMessages.Release();
        _cookedAssetsFile.Dispose();
        Directory.Delete(_folder, true);
    }

    [Theory]
    [InlineData("map.json")]
    [InlineData("Map.json")]
    public void GivenABuiltGame_WhenARawAssetIsOpened_ThenItIsOpenWhateverTheCapitals(string path)
    {
        UseARawAsset("Old");
        Assert.True(Assets.HasRaw());

        var reader = Assets.OpenRaw(Encoding.UTF8.GetBytes(path));

        Assert.True(reader.IsOpen);
        reader.Close();
    }

    [Fact]
    public void WhenARawAssetsPathLeavesItsFolder_ThenItIsNotOpened()
    {
        UseARawAsset("Old");

        var reader = Assets.OpenRaw("../raw/map.json"u8);

        Assert.False(reader.IsOpen);
        Assert.Equal(ErrorCode.NotParsed, reader.GetSize().Error.Code);
    }

    [Fact]
    public void GivenARawAssetThatIsNotThere_WhenItIsOpened_ThenTheLogNamesItAsTheGameDoes()
    {
        UseARawAsset("Old");

        var reader = Assets.OpenRaw("maps/missing.json"u8);

        Assert.Equal(ErrorCode.FileMissing, reader.GetSize().Error.Code);
        Assert.Contains("'maps/missing.json'", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABuiltGame_WhenARawAssetIsReplaced_ThenItsFileHasTheNewBytes()
    {
        UseARawAsset("Old");

        Assert.False(Assets.ReplaceRaw("Map.json"u8, "New"u8).IsError);

        Assert.Equal("New", DotNetFile.ReadAllText(RawFile));
    }

    [Fact]
    public void WhenAReplacedRawAssetsPathLeavesItsFolder_ThenItIsNotParsed()
    {
        UseARawAsset("Old");

        Assert.Equal(ErrorCode.NotParsed, Assets.ReplaceRaw("../raw/map.json"u8, "New"u8).Error.Code);

        Assert.Equal("Old", DotNetFile.ReadAllText(RawFile));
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
        const int systemPathBytes = File.MaximumPathLength - 6;
        UseARawAsset("Old");
        var rawFolderBytes = Encoding.UTF8.GetByteCount(Path.Combine(_folder, "raw")) + 1;
        var path = Encoding.UTF8.GetBytes(new string('a', systemPathBytes - rawFolderBytes));

        Assert.Equal(ErrorCode.OutOfRange, Assets.ReplaceRaw(path, "New"u8).Error.Code);
    }

    [Fact]
    public void GivenAPublishedGame_WhenARawAssetIsUsed_ThenItIsMissing()
    {
        Assert.False(Assets.HasRaw());
        Assert.Equal(ErrorCode.FileMissing, Assets.OpenRaw("map.json"u8).GetSize().Error.Code);
        Assert.Equal(ErrorCode.FileMissing, Assets.ReplaceRaw("map.json"u8, "New"u8).Error.Code);
    }

    private void UseARawAsset(string text)
    {
        var cookedFolder = Path.Combine(_folder, "cooked");
        _ = Directory.CreateDirectory(cookedFolder);
        _ = Directory.CreateDirectory(Path.Combine(_folder, "raw"));
        DotNetFile.WriteAllText(RawFile, text);
        _cookedAssetsFile.Write(cookedFolder);
    }
}
