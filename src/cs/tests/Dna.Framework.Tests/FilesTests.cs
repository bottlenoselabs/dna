// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FilesTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void AFileHasWhatWasWrittenToIt()
    {
        Assert.False(Files.Create(Encoding.UTF8.GetBytes(_path), out var file).IsError);
        Assert.True(Files.Write(file, "Hello, "u8));
        Assert.True(Files.Write(file, "日本語"u8));
        Files.Close(file);

        var read = Files.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.Equal("Hello, 日本語", Encoding.UTF8.GetString(block.Bytes));
        Memory.Allocator.Free(block);
    }

    [Fact]
    public void CreatingAFileEmptiesIt()
    {
        File.WriteAllText(_path, "Old");
        Assert.False(Files.Create(Encoding.UTF8.GetBytes(_path), out var file).IsError);
        Files.Close(file);

        var read = Files.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Fact]
    public void AMissingFileCantBeRead()
    {
        var read = Files.ReadAll(Encoding.UTF8.GetBytes(_path), Memory.Allocator, out var block);

        Assert.Equal(ErrorCode.FileMissing, read.Error.Code);
        Assert.True(block.IsEmpty);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\0b")]
    public void APathMustBeAPath(string path)
    {
        Assert.Equal(ErrorCode.FileUnwritable, Files.Create(Encoding.UTF8.GetBytes(path), out _).Error.Code);
        Assert.Equal(ErrorCode.FileUnreadable, Files.ReadAll(Encoding.UTF8.GetBytes(path), Memory.Allocator, out _).Error.Code);
    }
}
