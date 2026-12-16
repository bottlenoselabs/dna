// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public void Dispose()
    {
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void AFileHasWhatWasWrittenToIt()
    {
        var created = File.Create(Encoding.UTF8.GetBytes(_path));
        Assert.False(created.IsError);
        var file = created.Value;
        Assert.True(file.IsOpen);
        Assert.True(file.Write("Hello, "u8));
        Assert.True(file.Write("日本語"u8));
        file.Close();

        var read = File.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void CreatingAFileEmptiesIt()
    {
        System.IO.File.WriteAllText(_path, "Old");
        var created = File.Create(Encoding.UTF8.GetBytes(_path));
        Assert.False(created.IsError);
        created.Value.Close();

        var read = File.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Fact]
    public void AMissingFileCantBeRead()
    {
        var read = File.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.Equal(ErrorCode.FileMissing, read.Error.Code);
        Assert.True(block.IsEmpty);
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
    public void AFileThatIsntOpenDoesNothing()
    {
        var file = default(File);

        Assert.False(file.IsOpen);
        Assert.False(file.Write("Hello"u8));
        Assert.False(file.Read(new byte[1]));
        Assert.Equal(-1, file.GetSize());
        file.Close();
    }
}
