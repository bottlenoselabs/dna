// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FilesTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    private byte[] PathBytes => Encoding.UTF8.GetBytes(_path);

    public void Dispose()
    {
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void AFileHasWhatWasWrittenToIt()
    {
        var created = Files.Create(FileFolder.System, PathBytes);
        Assert.False(created.IsError);
        var writer = created.Value;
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
        var opened = Files.Open(FileFolder.System, PathBytes);
        Assert.False(opened.IsError);
        var reader = opened.Value;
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
        var created = Files.Create(FileFolder.System, PathBytes);
        Assert.False(created.IsError);
        created.Value.Close();

        var read = ReadAll(PathBytes, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Fact]
    public void AMissingFileCantBeRead()
    {
        var opened = Files.Open(FileFolder.System, PathBytes);

        Assert.Equal(ErrorCode.FileMissing, opened.Error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\0b")]
    public void APathMustBeAPath(string path)
    {
        Assert.Equal(ErrorCode.FileUnwritable, Files.Create(FileFolder.System, Encoding.UTF8.GetBytes(path)).Error.Code);
        Assert.Equal(ErrorCode.FileUnreadable, Files.Open(FileFolder.System, Encoding.UTF8.GetBytes(path)).Error.Code);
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
        Assert.Equal(ErrorCode.OutOfRange, Files.Open((FileFolder)99, PathBytes).Error.Code);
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
        block = default;
        var opened = Files.Open(FileFolder.System, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out block);
        reader.Close();
        return read;
    }
}
