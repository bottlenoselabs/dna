// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FileGameFolderTests : IDisposable
{
    private readonly string _folderName = "dna-game-folder-" + Guid.NewGuid().ToString("N");

    private string FolderPath => Path.Combine(AppContext.BaseDirectory, _folderName);

    public void Dispose()
    {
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
    public void APathInTheGameFolderIsValid(string path)
    {
        Assert.True(File.IsGamePathValid(Encoding.UTF8.GetBytes(path)));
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
    public void APathOutsideTheGameFolderIsntValid(string path)
    {
        Assert.False(File.IsGamePathValid(Encoding.UTF8.GetBytes(path)));
    }

    [Theory]
    [InlineData("/games/planet/", false, "/games/planet/Shaders/Planet.shader")]
    [InlineData("", false, "Shaders/Planet.shader")]
    [InlineData("C:\\Games\\Planet\\", true, "\\\\?\\C:\\Games\\Planet\\Shaders\\Planet.shader")]
    [InlineData("\\\\server\\share\\Planet\\", true, "\\\\?\\UNC\\server\\share\\Planet\\Shaders\\Planet.shader")]
    [InlineData("\\\\?\\C:\\Planet\\", true, "\\\\?\\C:\\Planet\\Shaders\\Planet.shader")]
    [InlineData("bin\\", true, "bin\\Shaders\\Planet.shader")]
    public void APathIsJoinedToTheGameFolderInTheOperatingSystemsForm(
        string folder,
        bool isWindows,
        string expected)
    {
        var destination = new byte[File.MaximumPathLength];

        var length = File.Join(Encoding.UTF8.GetBytes(folder), "Shaders/Planet.shader"u8, isWindows, destination);

        Assert.Equal(expected, Encoding.UTF8.GetString(destination, 0, length));
    }

    [Fact]
    public void APathTooLongForTheDestinationIsntJoined()
    {
        var destination = new byte[16];

        Assert.Equal(-1, File.Join("/games/planet/"u8, "Shaders/Planet.shader"u8, false, destination));
    }

    [Theory]
    [InlineData("/usr/local/share/dotnet/dotnet", true)]
    [InlineData("C:\\Program Files\\dotnet\\DOTNET.EXE", true)]
    [InlineData("dotnet", true)]
    [InlineData("/games/planet/Planet", false)]
    [InlineData("/games/dotnet/dotnetgame", false)]
    public void TheDotNetHostIsKnownByItsName(string executable, bool isHost)
    {
        Assert.Equal(isHost, File.IsDotNetHost(Encoding.UTF8.GetBytes(executable)));
    }

    [Theory]
    [InlineData("bin/Game.dll\0--no-window\0", "bin/Game.dll")]
    [InlineData("exec\0--runtimeconfig\0Game.runtimeconfig.json\0C:\\Games\\Game.DLL\0", "C:\\Games\\Game.DLL")]
    [InlineData("--no-window\0", "")]
    [InlineData("", "")]
    public void TheGamesAssemblyIsTheFirstDllOnTheCommandLine(string arguments, string expected)
    {
        var assembly = File.FindAssembly(Encoding.UTF8.GetBytes(arguments));

        Assert.Equal(expected, Encoding.UTF8.GetString(assembly));
    }

    [Fact]
    public void AFileIsReadFromTheGameFolder()
    {
        Directory.CreateDirectory(FolderPath);
        System.IO.File.WriteAllText(Path.Combine(FolderPath, "hello.txt"), "Hello, 日本語");

        var read = File.ReadAll(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/hello.txt"), Memory.Allocator, out var block);

        Assert.False(read.IsError, Utf8Strings.ToString(read.Error));
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AFileIsOpenedFromTheGameFolder()
    {
        Directory.CreateDirectory(FolderPath);
        System.IO.File.WriteAllText(Path.Combine(FolderPath, "size.txt"), "0123456789");

        var opened = File.Open(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/size.txt"));
        Assert.False(opened.IsError, Utf8Strings.ToString(opened.Error));
        var reader = opened.Value;
        var size = reader.GetSize();
        reader.Close();

        Assert.Equal(10, size.Value);
    }

    [Fact]
    public void AMissingFileInTheGameFolderIsAnError()
    {
        var read = File.ReadAll(FileFolder.Game, Encoding.UTF8.GetBytes(_folderName + "/missing.txt"), Memory.Allocator, out var block);

        Assert.Equal(ErrorCode.FileMissing, read.Error.Code);
        Assert.True(block.IsEmpty);
    }

    [Fact]
    public void APathOutsideTheGameFolderIsAnError()
    {
        var opened = File.Open(FileFolder.Game, "../secret.txt"u8);

        Assert.Equal(ErrorCode.NotParsed, opened.Error.Code);
        Assert.Contains("../secret.txt", Utf8Strings.ToString(opened.Error), StringComparison.Ordinal);
    }
}
