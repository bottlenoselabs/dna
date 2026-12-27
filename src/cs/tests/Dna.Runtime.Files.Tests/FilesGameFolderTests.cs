// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class FilesGameFolderTests : IDisposable
{
    private readonly string _folderName = "dna-game-folder-" + Guid.NewGuid().ToString("N");

    public FilesGameFolderTests()
    {
        LogMessages.Capture();
    }

    private string FolderPath => Path.Combine(AppContext.BaseDirectory, _folderName);

    public void Dispose()
    {
        LogMessages.Release();
        if (Directory.Exists(FolderPath))
        {
            Directory.Delete(FolderPath, true);
        }
    }

    [Theory]
    [InlineData("a")]
    [InlineData("Shaders/Triangle.shader")]
    [InlineData("textures/planet/grass.png")]
    [InlineData("名前/ファイル.txt")]
    [InlineData(".hidden/a..b")]
    public void GivenAPathInTheGameFolder_WhenItIsChecked_ThenItIsValid(string path)
    {
        Assert.True(Files.IsGamePathValid(Encoding.UTF8.GetBytes(path)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/a")]
    [InlineData("a/")]
    [InlineData("a//b")]
    [InlineData(".")]
    [InlineData("./a")]
    [InlineData("a/../b")]
    [InlineData("..")]
    [InlineData("a\\b")]
    [InlineData("C:/a")]
    [InlineData("a\0b")]
    public void GivenAPathOutsideTheGameFolder_WhenItIsChecked_ThenItIsNotValid(string path)
    {
        Assert.False(Files.IsGamePathValid(Encoding.UTF8.GetBytes(path)));
    }

    [Theory]
    [InlineData("Shaders/Triangle.shader", "shaders/triangle.shader")]
    [InlineData("textures/GRASS_[Z].png", "textures/grass_[z].png")]
    [InlineData("É/名前.TXT", "É/名前.txt")]
    public void WhenAnAssetsNameIsWritten_ThenItsLettersFromAToZAreInLowerCase(string path, string expected)
    {
        var destination = new byte[Files.MaximumPathLength];

        var length = Files.WriteAssetName(Encoding.UTF8.GetBytes(path), destination, out _);

        Assert.Equal(expected, Encoding.UTF8.GetString(destination, 0, length));
    }

    [Fact]
    public void GivenAPathOutsideTheAssets_WhenItsNameIsWritten_ThenItHasNone()
    {
        Assert.Equal(-1, Files.WriteAssetName("../Secret.txt"u8, new byte[Files.MaximumPathLength], out var error));
        Assert.Equal(ErrorCode.NotParsed, error.Code);
    }

    [Theory]
    [InlineData("/games/planet/", false, "/games/planet/Shaders/Planet.shader")]
    [InlineData("", false, "Shaders/Planet.shader")]
    [InlineData("C:\\Games\\Planet\\", true, "\\\\?\\C:\\Games\\Planet\\Shaders\\Planet.shader")]
    [InlineData("\\\\server\\share\\Planet\\", true, "\\\\?\\UNC\\server\\share\\Planet\\Shaders\\Planet.shader")]
    [InlineData("\\\\?\\C:\\Planet\\", true, "\\\\?\\C:\\Planet\\Shaders\\Planet.shader")]
    [InlineData("bin\\", true, "bin\\Shaders\\Planet.shader")]
    public void WhenAPathIsJoinedToTheGameFolder_ThenItIsInTheOperatingSystemsForm(
        string folder,
        bool isWindows,
        string expected)
    {
        var destination = new byte[Files.MaximumPathLength];

        var length = Files.Join(Encoding.UTF8.GetBytes(folder), "Shaders/Planet.shader"u8, isWindows, destination);

        Assert.Equal(expected, Encoding.UTF8.GetString(destination, 0, length));
    }

    [Fact]
    public void GivenAPathTooLongForTheDestination_WhenItIsJoined_ThenItIsAnError()
    {
        var destination = new byte[16];

        Assert.Equal(-1, Files.Join("/games/planet/"u8, "Shaders/Planet.shader"u8, false, destination));
    }

    [Theory]
    [InlineData("/usr/local/share/dotnet/dotnet", true)]
    [InlineData("C:\\Program Files\\dotnet\\DOTNET.EXE", true)]
    [InlineData("dotnet", true)]
    [InlineData("/games/planet/Planet", false)]
    [InlineData("/games/dotnet/dotnetgame", false)]
    public void WhenAnExecutableIsChecked_ThenTheDotNetHostIsKnownByItsName(string executable, bool isHost)
    {
        Assert.Equal(isHost, Files.IsDotNetHost(Encoding.UTF8.GetBytes(executable)));
    }

    [Theory]
    [InlineData("bin/Game.dll\0--no-window\0", "bin/Game.dll")]
    [InlineData("exec\0--runtimeconfig\0Game.runtimeconfig.json\0C:\\Games\\Game.DLL\0", "C:\\Games\\Game.DLL")]
    [InlineData("--no-window\0", "")]
    [InlineData("", "")]
    public void WhenTheGamesAssemblyIsLookedFor_ThenItIsTheFirstDllOnTheCommandLine(string arguments, string expected)
    {
        var assembly = Files.FindAssembly(Encoding.UTF8.GetBytes(arguments));

        Assert.Equal(expected, Encoding.UTF8.GetString(assembly));
    }

    [Fact]
    public void GivenAFileInTheGameFolder_WhenItIsRead_ThenItHasItsText()
    {
        Directory.CreateDirectory(FolderPath);
        File.WriteAllText(Path.Combine(FolderPath, "hello.txt"), "Hello, 日本語");

        var reader = Files.Open(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/hello.txt"));
        var read = reader.ReadAll(Memory.Allocator, out var block);
        reader.Close();

        Assert.False(read.IsError, Utf8Strings.ToString(read.Error));
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void GivenAFileInTheGameFolder_WhenItIsOpened_ThenItHasItsSize()
    {
        Directory.CreateDirectory(FolderPath);
        File.WriteAllText(Path.Combine(FolderPath, "size.txt"), "0123456789");

        var reader = Files.Open(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/size.txt"));
        var size = reader.GetSize();
        reader.Close();

        Assert.Equal(10, size.Value);
    }

    [Fact]
    public void GivenAMissingFileInTheGameFolder_WhenItIsOpened_ThenItIsAnErrorAndLogged()
    {
        var reader = Files.Open(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/missing.txt"));

        Assert.Equal(ErrorCode.FileMissing, reader.GetSize().Error.Code);
        Assert.Contains("missing.txt", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPathOutsideTheGameFolder_WhenItIsOpened_ThenItIsAnErrorAndLogged()
    {
        var reader = Files.Open(FileFolder.Game, "../secret.txt"u8);

        Assert.Equal(ErrorCode.NotParsed, reader.GetSize().Error.Code);
        Assert.Contains("../secret.txt", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }
}
