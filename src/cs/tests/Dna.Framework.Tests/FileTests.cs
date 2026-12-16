// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FileTests : IDisposable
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
        var created = File.Create(PathBytes);
        Assert.False(created.IsError);
        var file = created.Value;
        Assert.True(file.IsOpen);
        Assert.False(file.Write("Hello, "u8).IsError);
        Assert.False(file.Write("日本語"u8).IsError);
        file.Close();

        var read = File.ReadAll(PathBytes, Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void AFileIsReadFromAnyOffset()
    {
        System.IO.File.WriteAllText(_path, "0123456789");
        var opened = File.Open(PathBytes);
        Assert.False(opened.IsError);
        var file = opened.Value;
        var destination = new byte[4];

        var size = file.GetSize();
        var middle = file.Read(destination, 3);
        var middleText = Encoding.UTF8.GetString(destination);
        var end = file.Read(destination, 8);
        var past = file.Read(destination, 20);
        var start = file.Read(destination, 0);
        file.Close();

        Assert.Equal(10, size.Value);
        Assert.Equal(4, middle.Value);
        Assert.Equal("3456", middleText);
        Assert.Equal(2, end.Value);
        Assert.Equal(0, past.Value);
        Assert.Equal(4, start.Value);
        Assert.Equal("0123", Encoding.UTF8.GetString(destination));
        Assert.Equal(ErrorCode.OutOfRange, file.Read(destination, -1).Error.Code);
    }

    [Fact]
    public void TheStartOfAFileIsReadByItsPath()
    {
        System.IO.File.WriteAllText(_path, "Hello, world");
        var destination = new byte[5];

        var read = File.Read(PathBytes, destination);

        Assert.Equal(5, read.Value);
        Assert.Equal("Hello", Encoding.UTF8.GetString(destination));
    }

    [Fact]
    public void CreatingAFileEmptiesIt()
    {
        System.IO.File.WriteAllText(_path, "Old");
        var created = File.Create(PathBytes);
        Assert.False(created.IsError);
        created.Value.Close();

        var read = File.ReadAll(PathBytes, Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Fact]
    public void AMissingFileCantBeRead()
    {
        var read = File.ReadAll(PathBytes, Memory.Allocator, out var block);

        Assert.Equal(ErrorCode.FileMissing, read.Error.Code);
        Assert.True(block.IsEmpty);
        Assert.Equal(ErrorCode.FileMissing, File.Read(PathBytes, new byte[1]).Error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\0b")]
    public void APathMustBeAPath(string path)
    {
        Assert.Equal(ErrorCode.FileUnwritable, File.Create(Encoding.UTF8.GetBytes(path)).Error.Code);
        Assert.Equal(ErrorCode.FileUnreadable, File.Open(Encoding.UTF8.GetBytes(path)).Error.Code);
        Assert.Equal(ErrorCode.FileUnreadable, File.ReadAll(Encoding.UTF8.GetBytes(path), Memory.Allocator, out _).Error.Code);
    }

    [Fact]
    public void AFileThatIsntOpenIsAnError()
    {
        var file = default(File);

        Assert.False(file.IsOpen);
        Assert.Equal(ErrorCode.Destroyed, file.Write("Hello"u8).Error.Code);
        Assert.Equal(ErrorCode.Destroyed, file.Read(new byte[1], 0).Error.Code);
        Assert.Equal(ErrorCode.Destroyed, file.GetSize().Error.Code);
        file.Close();
    }

    [Fact]
    public void AFolderIsCreatedOnceAndThenIsThere()
    {
        var folder = Path.Combine(Path.GetTempPath(), "dna-folder-" + Guid.NewGuid().ToString("N"));

        var created = File.CreateFolder(Encoding.UTF8.GetBytes(folder));
        var createdAgain = File.CreateFolder(Encoding.UTF8.GetBytes(folder));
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

        Assert.Equal(ErrorCode.FileUnwritable, File.CreateFolder(PathBytes).Error.Code);
    }
}
