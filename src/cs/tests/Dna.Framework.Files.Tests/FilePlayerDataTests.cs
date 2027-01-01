// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class FilePlayerDataTests : IDisposable
{
    public FilePlayerDataTests()
    {
        LogMessages.Capture();
        Assert.False(File.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    public void Dispose()
    {
        LogMessages.Release();
        PlayerDataFolder.Delete();
    }

    [Fact]
    public void WhenAFileIsWrittenInFoldersThatAreNotThere_ThenItIsThereWithItsText()
    {
        var writer = File.Create(FileFolder.PlayerData, "Saves/First/World.save"u8);
        Assert.False(writer.Write("Planet"u8).IsError);
        writer.Close();

        Assert.Equal("Planet", DotNetFile.ReadAllText(PlayerDataFolder.GetPath("Saves/First/World.save")));
        Assert.True(File.Exists(FileFolder.PlayerData, "Saves/First/World.save"u8));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoFolder_WhenAFileIsReplacedTwice_ThenItHasTheLastText()
    {
        Assert.False(File.Replace(FileFolder.PlayerData, "Scores.txt"u8, "1200"u8).IsError);
        Assert.False(File.Replace(FileFolder.PlayerData, "Scores.txt"u8, "90"u8).IsError);

        Assert.Equal("90", DotNetFile.ReadAllText(PlayerDataFolder.GetPath("Scores.txt")));
        Assert.False(DotNetFile.Exists(PlayerDataFolder.GetPath("Scores.txt.writing")));
    }

    [Fact]
    public void WhenAFolderIsCreatedInOneThatIsNotThere_ThenBothAreThere()
    {
        Assert.False(File.CreateFolder(FileFolder.PlayerData, "Saves/First"u8).IsError);

        Assert.True(Directory.Exists(PlayerDataFolder.GetPath("Saves/First")));
    }

    [Fact]
    public void GivenNoFolder_WhenAFileIsLookedFor_ThenNoFolderIsCreated()
    {
        Assert.False(File.Exists(FileFolder.PlayerData, "Scores.txt"u8));

        Assert.False(Directory.Exists(PlayerDataFolder.FolderPath));
    }

    [Fact]
    public void GivenAFile_WhenAnotherIsWrittenInsideOfIt_ThenItIsUnwritableAndTheFileStays()
    {
        Assert.False(File.Replace(FileFolder.PlayerData, "Saves"u8, "A file"u8).IsError);

        Assert.Equal(ErrorCode.FileUnwritable, File.Replace(FileFolder.PlayerData, "Saves/First.save"u8, "New"u8).Error.Code);

        Assert.Equal("A file", DotNetFile.ReadAllText(PlayerDataFolder.GetPath("Saves")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("../other-game/Scores.txt")]
    [InlineData("/Scores.txt")]
    [InlineData("Saves\\First.save")]
    public void WhenAPathGoesOutOfThePlayersFolder_ThenItIsNotParsedAndNothingIsCreated(string path)
    {
        Assert.Equal(ErrorCode.NotParsed, File.Replace(FileFolder.PlayerData, Encoding.UTF8.GetBytes(path), "New"u8).Error.Code);
        Assert.False(Directory.Exists(PlayerDataFolder.FolderPath));
    }

    [Fact]
    public void WhenAPathIsTooLong_ThenItIsOutOfRange()
    {
        var path = new byte[File.MaximumPathLength];
        path.AsSpan().Fill((byte)'a');
        var destination = new byte[File.MaximumPathLength];

        Assert.Equal(-1, File.WritePlayerDataPath(path, destination, out var error));
        Assert.Equal(ErrorCode.OutOfRange, error.Code);
    }

    [Fact]
    public void GivenTooLittleRoom_WhenAPathIsWritten_ThenItIsOutOfRange()
    {
        var destination = new byte[8];

        Assert.Equal(-1, File.WritePlayerDataPath("Scores.txt"u8, destination, out var error));
        Assert.Equal(ErrorCode.OutOfRange, error.Code);
    }

    [Theory]
    [InlineData("arenaos")]
    [InlineData("bottlenoselabs.arenaos")]
    [InlineData("a-studio.game_2")]
    [InlineData("0123456789012345678901234567890")]
    public void WhenAnIdCanNameAFolder_ThenItIsValid(string id)
    {
        Assert.True(File.IsGameIdValid(Encoding.UTF8.GetBytes(id)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(".hidden")]
    [InlineData("game.")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("C:")]
    [InlineData("My game")]
    [InlineData("arenaOS")]
    [InlineData("名前")]
    [InlineData("01234567890123456789012345678901")]
    public void WhenAnIdCannotNameAFolderOnEverySystem_ThenItIsNotValidAndNotParsed(string id)
    {
        Assert.False(File.IsGameIdValid(Encoding.UTF8.GetBytes(id)));
        Assert.Equal(ErrorCode.NotParsed, File.SetGameId(Encoding.UTF8.GetBytes(id)).Error.Code);
    }
}
