// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class FilesTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public FilesTests()
    {
        LogMessages.Capture();
    }

    private string WritingPath => _path + ".writing";

    private byte[] PathBytes => Encoding.UTF8.GetBytes(_path);

    public void Dispose()
    {
        LogMessages.Release();
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void AFileHasWhatWasWrittenToIt()
    {
        var writer = Files.Create(FileFolder.System, PathBytes);
        Assert.True(writer.IsOpen);
        Assert.False(writer.Write("Hello, "u8).IsError);
        Assert.False(writer.Write("日本語"u8).IsError);
        writer.Close();

        var read = ReadAll(PathBytes, out var block);

        Assert.False(read.IsError);
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AFileIsReadFromAnyOffset()
    {
        System.IO.File.WriteAllText(_path, "0123456789");
        var reader = Files.Open(FileFolder.System, PathBytes);
        Assert.True(reader.IsOpen);
        var destination = new byte[4];

        var size = reader.GetSize();
        var middle = reader.Read(destination, 3);
        var middleText = Encoding.UTF8.GetString(destination);
        var end = reader.Read(destination, 8);
        var past = reader.Read(destination, 20);
        var start = reader.Read(destination, 0);
        reader.Close();

        Assert.Equal(10, size.Value);
        Assert.Equal(4, middle.Value);
        Assert.Equal("3456", middleText);
        Assert.Equal(2, end.Value);
        Assert.Equal(0, past.Value);
        Assert.Equal(4, start.Value);
        Assert.Equal("0123", Encoding.UTF8.GetString(destination));
        Assert.Equal(ErrorCode.OutOfRange, reader.Read(destination, -1).Error.Code);
    }

    [Fact]
    public void CreatingAFileEmptiesIt()
    {
        System.IO.File.WriteAllText(_path, "Old");
        var writer = Files.Create(FileFolder.System, PathBytes);
        Assert.True(writer.IsOpen);
        writer.Close();

        var read = ReadAll(PathBytes, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("A much longer old text")]
    public void AReplacedFileHasOnlyTheNewText(string? old)
    {
        if (old != null)
        {
            System.IO.File.WriteAllText(_path, old);
        }

        Assert.False(Files.Replace(FileFolder.System, PathBytes, "New"u8).IsError);

        Assert.Equal("New", System.IO.File.ReadAllText(_path));
        Assert.False(System.IO.File.Exists(WritingPath));
    }

    [Fact]
    public void AFileThatCantBeReplacedKeepsItsText()
    {
        System.IO.File.WriteAllText(_path, "Old");
        _ = Directory.CreateDirectory(WritingPath);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);
        Directory.Delete(WritingPath);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", System.IO.File.ReadAllText(_path));
    }

    [Fact]
    public void AReadOnlyFileIsntReplaced()
    {
        System.IO.File.WriteAllText(_path, "Old");
        System.IO.File.SetAttributes(_path, FileAttributes.ReadOnly);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);
        System.IO.File.SetAttributes(_path, FileAttributes.Normal);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", System.IO.File.ReadAllText(_path));
        Assert.False(System.IO.File.Exists(WritingPath));
    }

    [Theory]
    [InlineData("/dev/full")]
    [InlineData("/dev/null")]
    public void AFileThatCantBeWrittenOrFlushedKeepsItsText(string device)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux has a device that can't be written and one that can't be flushed.");
        System.IO.File.WriteAllText(_path, "Old");
        _ = System.IO.File.CreateSymbolicLink(WritingPath, device);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", System.IO.File.ReadAllText(_path));
        Assert.False(System.IO.File.Exists(WritingPath));
    }

    [Fact]
    public void WhatCantBeMovedIsntLeftBehind()
    {
        _ = Directory.CreateDirectory(_path);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);
        Directory.Delete(_path);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.False(System.IO.File.Exists(WritingPath));
    }

    [Fact]
    public void APathWithoutRoomForTheSecondFileIsAnError()
    {
        var path = new byte[Files.MaximumPathLength];
        path.AsSpan().Fill((byte)'a');

        Assert.Equal(ErrorCode.OutOfRange, Files.Replace(FileFolder.System, path, "New"u8).Error.Code);
    }

    [Fact]
    public void OnlyAFileThatsThereExistsAndAskingLogsNothing()
    {
        Assert.False(Files.Exists(FileFolder.System, PathBytes));
        System.IO.File.WriteAllText(_path, "Here");

        Assert.True(Files.Exists(FileFolder.System, PathBytes));
        Assert.False(Files.Exists(FileFolder.Game, "../outside.txt"u8));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void AMissingFileCantBeRead()
    {
        var reader = Files.Open(FileFolder.System, PathBytes);
        var read = reader.ReadAll(Memory.Allocator, out var block);
        var size = reader.GetSize();
        reader.Close();

        Assert.False(reader.IsOpen);
        Assert.Equal(ErrorCode.FileMissing, read.Error.Code);
        Assert.Equal(ErrorCode.FileMissing, size.Error.Code);
        Assert.True(block.IsEmpty);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains(_path, message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFileThatCantBeCreatedIsLoggedOnce()
    {
        var path = Path.Combine(_path, "inside.txt");
        System.IO.File.WriteAllText(_path, "File");

        var writer = Files.Create(FileFolder.System, Encoding.UTF8.GetBytes(path));
        var written = writer.Write("Hello"u8);
        writer.Close();

        Assert.False(writer.IsOpen);
        Assert.Equal(ErrorCode.FileUnwritable, written.Error.Code);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains(path, message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\0b")]
    public void APathMustBeAPath(string path)
    {
        Assert.Equal(ErrorCode.FileUnwritable, Files.Create(FileFolder.System, Encoding.UTF8.GetBytes(path)).Write("Hello"u8).Error.Code);
        Assert.Equal(ErrorCode.FileUnreadable, Files.Open(FileFolder.System, Encoding.UTF8.GetBytes(path)).GetSize().Error.Code);
        Assert.Equal(2, LogMessages.Messages.Count);
    }

    [Fact]
    public void AFileThatIsntOpenIsAnError()
    {
        var reader = default(FileReader);
        var writer = default(FileWriter);

        Assert.False(reader.IsOpen);
        Assert.False(writer.IsOpen);
        Assert.Equal(ErrorCode.Destroyed, writer.Write("Hello"u8).Error.Code);
        Assert.Equal(ErrorCode.Destroyed, reader.Read(new byte[1], 0).Error.Code);
        Assert.Equal(ErrorCode.Destroyed, reader.GetSize().Error.Code);
        Assert.Equal(ErrorCode.Destroyed, reader.ReadAll(Memory.Allocator, out _).Error.Code);
        reader.Close();
        writer.Close();
    }

    [Fact]
    public void AFolderThatIsntOneIsAnError()
    {
        Assert.Equal(ErrorCode.OutOfRange, Files.Open((FileFolder)99, PathBytes).GetSize().Error.Code);
    }

    [Fact]
    public void AFolderIsCreatedOnceAndThenIsThere()
    {
        var folder = Path.Combine(Path.GetTempPath(), "dna-folder-" + Guid.NewGuid().ToString("N"));

        var created = Files.CreateFolder(FileFolder.System, Encoding.UTF8.GetBytes(folder));
        var createdAgain = Files.CreateFolder(FileFolder.System, Encoding.UTF8.GetBytes(folder));
        var isThere = Directory.Exists(folder);
        Directory.Delete(folder);

        Assert.False(created.IsError);
        Assert.False(createdAgain.IsError);
        Assert.True(isThere);
    }

    [Fact]
    public void AFolderCantBeWhereAFileIs()
    {
        System.IO.File.WriteAllText(_path, "File");

        Assert.Equal(ErrorCode.FileUnwritable, Files.CreateFolder(FileFolder.System, PathBytes).Error.Code);
    }

    private static Result ReadAll(byte[] path, out MemoryBlock block)
    {
        var reader = Files.Open(FileFolder.System, path);
        var read = reader.ReadAll(Memory.Allocator, out block);
        reader.Close();
        return read;
    }
}
