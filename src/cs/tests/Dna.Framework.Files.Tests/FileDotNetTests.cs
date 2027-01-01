// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class FileDotNetTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public FileDotNetTests()
    {
        LogMessages.Capture();
    }

    private string WritingPath => _path + ".writing";

    private byte[] PathBytes => Encoding.UTF8.GetBytes(_path);

    public void Dispose()
    {
        LogMessages.Release();
        DotNetFile.Delete(_path);
    }

    [Fact]
    public void GivenAReadOnlyFile_WhenItIsReplaced_ThenItKeepsItsText()
    {
        DotNetFile.WriteAllText(_path, "Old");
        DotNetFile.SetAttributes(_path, FileAttributes.ReadOnly);

        var replaced = File.Replace(FileFolder.System, PathBytes, "New"u8);
        DotNetFile.SetAttributes(_path, FileAttributes.Normal);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", DotNetFile.ReadAllText(_path));
        Assert.False(DotNetFile.Exists(WritingPath));
    }

    [Theory]
    [InlineData("/dev/full")]
    [InlineData("/dev/null")]
    public void GivenAFileThatCannotBeWrittenOrFlushed_WhenItIsReplaced_ThenItKeepsItsText(string device)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux has a device that can't be written and one that can't be flushed.");
        DotNetFile.WriteAllText(_path, "Old");
        _ = DotNetFile.CreateSymbolicLink(WritingPath, device);

        var replaced = File.Replace(FileFolder.System, PathBytes, "New"u8);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", DotNetFile.ReadAllText(_path));
        Assert.False(DotNetFile.Exists(WritingPath));
    }

    [Fact]
    public void GivenAFileThatCannotBeOpened_WhenItIsLookedFor_ThenItExistsAndNothingIsLogged()
    {
        DotNetFile.WriteAllText(_path, "Here");
        using var lockedOnWindows = DotNetFile.Open(_path, FileMode.Open, FileAccess.Read, FileShare.None);
        if (!OperatingSystem.IsWindows())
        {
            DotNetFile.SetUnixFileMode(_path, UnixFileMode.None);
        }

        var exists = File.Exists(FileFolder.System, PathBytes);

        Assert.True(exists);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGamesId_WhenAPlayerDataPathIsWritten_ThenItIsWhereTheOperatingSystemExpectsIt()
    {
        var id = "dna-tests"u8;
        var destination = new byte[File.MaximumPathLength];
        Assert.False(File.SetGameId(id).IsError);

        var length = File.WritePlayerDataPath("Saves/First.save"u8, destination, out _);

        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        var prefix = OperatingSystem.IsWindows() ? @"\\?\" : string.Empty;
        Assert.Equal(prefix + Path.Combine(folder, "dna-tests", "Saves", "First.save"), Encoding.UTF8.GetString(destination, 0, length));
    }
}
