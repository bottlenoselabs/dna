// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class FileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public FileTests()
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
    public void WhenAFileIsWritten_ThenItHasWhatWasWrittenToIt()
    {
        var writer = File.Create(FileFolder.System, PathBytes);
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
    public void GivenAFileThatIsBeingWritten_WhenItIsOpened_ThenWhatIsWrittenAfterwardsIsReadToo()
    {
        var writer = File.Create(FileFolder.System, PathBytes);
        Assert.False(writer.Write("Hello"u8).IsError);
        var destination = new byte[16];

        var reader = File.Open(FileFolder.System, PathBytes);
        Assert.False(writer.Write(", Ada"u8).IsError);
        var read = reader.Read(destination, 0);
        reader.Close();
        writer.Close();

        Assert.False(read.IsError);
        Assert.Equal("Hello, Ada", Encoding.UTF8.GetString(destination, 0, read.Value));
    }

    [Fact]
    public void WhenAFileIsReadFromAnyOffset_ThenItGivesWhatIsThere()
    {
        DotNetFile.WriteAllText(_path, "0123456789");
        var reader = File.Open(FileFolder.System, PathBytes);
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
    }

    [Fact]
    public void GivenAnOpenFile_WhenItIsReadBeforeItsStart_ThenItIsOutOfRange()
    {
        DotNetFile.WriteAllText(_path, "0123456789");
        var reader = File.Open(FileFolder.System, PathBytes);
        Assert.True(reader.IsOpen);
        var destination = new byte[4];

        Assert.Equal(ErrorCode.OutOfRange, reader.Read(destination, -1).Error.Code);
        reader.Close();
    }

    [Fact]
    public void GivenAFileWithText_WhenItIsCreatedAgain_ThenItIsEmpty()
    {
        DotNetFile.WriteAllText(_path, "Old");
        var writer = File.Create(FileFolder.System, PathBytes);
        Assert.True(writer.IsOpen);
        writer.Close();

        var read = ReadAll(PathBytes, out var block);

        Assert.False(read.IsError);
        Assert.True(block.IsEmpty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("A much longer old text")]
    public void WhenAFileIsReplaced_ThenItHasOnlyTheNewText(string? old)
    {
        if (old != null)
        {
            DotNetFile.WriteAllText(_path, old);
        }

        Assert.False(File.Replace(FileFolder.System, PathBytes, "New"u8).IsError);

        Assert.Equal("New", DotNetFile.ReadAllText(_path));
        Assert.False(DotNetFile.Exists(WritingPath));
    }

    [Fact]
    public void GivenAFileThatCannotBeReplaced_WhenItIsReplaced_ThenItKeepsItsText()
    {
        DotNetFile.WriteAllText(_path, "Old");
        _ = Directory.CreateDirectory(WritingPath);

        var replaced = File.Replace(FileFolder.System, PathBytes, "New"u8);
        Directory.Delete(WritingPath);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", DotNetFile.ReadAllText(_path));
    }

    [Fact]
    public void GivenAFolderInAFilesPlace_WhenTheFileIsReplaced_ThenTheNewTextIsNotLeftBehind()
    {
        _ = Directory.CreateDirectory(_path);

        var replaced = File.Replace(FileFolder.System, PathBytes, "New"u8);
        Directory.Delete(_path);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.False(DotNetFile.Exists(WritingPath));
    }

    [Fact]
    public void GivenAPathWithoutRoomForTheSecondFile_WhenItIsReplaced_ThenItIsAnError()
    {
        var path = new byte[File.MaximumPathLength];
        path.AsSpan().Fill((byte)'a');

        Assert.Equal(ErrorCode.OutOfRange, File.Replace(FileFolder.System, path, "New"u8).Error.Code);
    }

    [Fact]
    public void GivenAMissingFile_WhenItIsLookedFor_ThenItDoesNotExistAndNothingIsLogged()
    {
        Assert.False(File.Exists(FileFolder.System, PathBytes));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFile_WhenItIsLookedFor_ThenItExistsAndNothingIsLogged()
    {
        DotNetFile.WriteAllText(_path, "Here");

        Assert.True(File.Exists(FileFolder.System, PathBytes));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAPathOutsideTheGame_WhenItIsLookedFor_ThenItDoesNotExistAndNothingIsLogged()
    {
        Assert.False(File.Exists(FileFolder.Game, "../outside.txt"u8));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAMissingFile_WhenItIsRead_ThenItIsAnErrorAndLoggedOnce()
    {
        var reader = File.Open(FileFolder.System, PathBytes);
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
    public void GivenAFileThatCannotBeCreated_WhenItIsWritten_ThenItIsAnErrorAndLoggedOnce()
    {
        var path = Path.Combine(_path, "inside.txt");
        DotNetFile.WriteAllText(_path, "File");

        var writer = File.Create(FileFolder.System, Encoding.UTF8.GetBytes(path));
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
    public void GivenAPathThatIsNotOne_WhenAFileIsCreated_ThenItIsUnwritableAndLogged(string path)
    {
        Assert.Equal(ErrorCode.FileUnwritable, File.Create(FileFolder.System, Encoding.UTF8.GetBytes(path)).Write("Hello"u8).Error.Code);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\0b")]
    public void GivenAPathThatIsNotOne_WhenAFileIsOpened_ThenItIsUnreadableAndLogged(string path)
    {
        Assert.Equal(ErrorCode.FileUnreadable, File.Open(FileFolder.System, Encoding.UTF8.GetBytes(path)).GetSize().Error.Code);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFileThatIsNotOpen_WhenItIsReadOrWritten_ThenItIsAnError()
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
    public void GivenAFolderThatIsNotOne_WhenAFileIsOpenedInIt_ThenItIsAnError()
    {
        Assert.Equal(ErrorCode.OutOfRange, File.Open((FileFolder)99, PathBytes).GetSize().Error.Code);
    }

    [Fact]
    public void WhenAFolderIsCreatedTwice_ThenItIsThereWithoutAnError()
    {
        var folder = Path.Combine(Path.GetTempPath(), "dna-folder-" + Guid.NewGuid().ToString("N"));

        var created = File.CreateFolder(FileFolder.System, Encoding.UTF8.GetBytes(folder));
        var createdAgain = File.CreateFolder(FileFolder.System, Encoding.UTF8.GetBytes(folder));
        var isThere = Directory.Exists(folder);
        Directory.Delete(folder);

        Assert.False(created.IsError);
        Assert.False(createdAgain.IsError);
        Assert.True(isThere);
    }

    [Fact]
    public void GivenAFile_WhenAFolderIsCreatedInItsPlace_ThenItIsAnError()
    {
        DotNetFile.WriteAllText(_path, "File");

        Assert.Equal(ErrorCode.FileUnwritable, File.CreateFolder(FileFolder.System, PathBytes).Error.Code);
    }

    private static Result ReadAll(byte[] path, out MemoryBlock block)
    {
        var reader = File.Open(FileFolder.System, path);
        var read = reader.ReadAll(Memory.Allocator, out block);
        reader.Close();
        return read;
    }
}
