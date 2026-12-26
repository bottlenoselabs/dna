// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class FilesPlayerDataTests : IDisposable
{
    private const string LongPathPrefix = @"\\?\";

    public FilesPlayerDataTests()
    {
        LogMessages.Capture();
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    private static string FolderPath => GetPath("a")[..^2];

    public void Dispose()
    {
        LogMessages.Release();
        if (Directory.Exists(FolderPath))
        {
            Directory.Delete(FolderPath, true);
        }
    }

    [Fact]
    public void AFileIsWrittenInItsFoldersAndReadBack()
    {
        var writer = Files.Create(FileFolder.PlayerData, "Saves/First/World.save"u8);
        Assert.False(writer.Write("Planet"u8).IsError);
        writer.Close();

        Assert.Equal("Planet", File.ReadAllText(GetPath("Saves/First/World.save")));
        Assert.True(Files.Exists(FileFolder.PlayerData, "Saves/First/World.save"u8));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AFileIsReplacedAlsoWhenItsFolderIsntThere()
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, "Scores.txt"u8, "1200"u8).IsError);
        Assert.False(Files.Replace(FileFolder.PlayerData, "Scores.txt"u8, "90"u8).IsError);

        Assert.Equal("90", File.ReadAllText(GetPath("Scores.txt")));
        Assert.False(File.Exists(GetPath("Scores.txt.writing")));
    }

    [Fact]
    public void AFolderIsCreatedInFoldersThatArentThere()
    {
        Assert.False(Files.CreateFolder(FileFolder.PlayerData, "Saves/First"u8).IsError);

        Assert.True(Directory.Exists(GetPath("Saves/First")));
    }

    [Fact]
    public void LookingForAFileCreatesNoFolder()
    {
        Assert.False(Files.Exists(FileFolder.PlayerData, "Scores.txt"u8));

        Assert.False(Directory.Exists(FolderPath));
    }

    [Fact]
    public void AFileCantBeInAFile()
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, "Saves"u8, "A file"u8).IsError);

        Assert.Equal(ErrorCode.FileUnwritable, Files.Replace(FileFolder.PlayerData, "Saves/First.save"u8, "New"u8).Error.Code);

        Assert.Equal("A file", File.ReadAllText(GetPath("Saves")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("../other-game/Scores.txt")]
    [InlineData("/Scores.txt")]
    [InlineData("Saves\\First.save")]
    public void APathStaysInTheFolder(string path)
    {
        Assert.Equal(ErrorCode.NotParsed, Files.Replace(FileFolder.PlayerData, Encoding.UTF8.GetBytes(path), "New"u8).Error.Code);
        Assert.False(Directory.Exists(FolderPath));
    }

    [Fact]
    public void APathThatDoesntFitIsAnError()
    {
        var path = new byte[Files.MaximumPathLength];
        path.AsSpan().Fill((byte)'a');
        var destination = new byte[Files.MaximumPathLength];

        Assert.Equal(-1, Files.WritePlayerDataPath(path, destination, out var error));
        Assert.Equal(ErrorCode.OutOfRange, error.Code);
        Assert.Equal(-1, Files.WritePlayerDataPath("Scores.txt"u8, destination.AsSpan(0, 8), out error));
        Assert.Equal(ErrorCode.OutOfRange, error.Code);
    }

    [Theory]
    [InlineData("arenaos")]
    [InlineData("bottlenoselabs.arenaos")]
    [InlineData("a-studio.game_2")]
    [InlineData("0123456789012345678901234567890")]
    public void AnIdCanNameAFolder(string id)
    {
        Assert.True(Files.IsGameIdValid(Encoding.UTF8.GetBytes(id)));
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
    public void AnIdThatCantNameAFolderOnEverySystemIsAnError(string id)
    {
        Assert.False(Files.IsGameIdValid(Encoding.UTF8.GetBytes(id)));
        Assert.Equal(ErrorCode.NotParsed, Files.SetGameId(Encoding.UTF8.GetBytes(id)).Error.Code);
    }

    private static string GetPath(string path)
    {
        var destination = new byte[Files.MaximumPathLength];
        var length = Files.WritePlayerDataPath(Encoding.UTF8.GetBytes(path), destination, out _);
        var systemPath = Encoding.UTF8.GetString(destination, 0, length);
        return systemPath.StartsWith(LongPathPrefix, StringComparison.Ordinal) ? systemPath[LongPathPrefix.Length..] : systemPath;
    }
}
