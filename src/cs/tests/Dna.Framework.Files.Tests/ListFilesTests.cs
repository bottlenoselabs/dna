// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ListFilesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-list-" + Guid.NewGuid().ToString("N"));

    public ListFilesTests()
    {
        _ = Directory.CreateDirectory(_folder);
    }

    private byte[] FolderBytes => Encoding.UTF8.GetBytes(_folder);

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void GivenFilesAndAFolder_WhenTheyAreListed_ThenOnlyTheFilesAreEachEndedByAZero()
    {
        DotNetFile.WriteAllText(Path.Combine(_folder, "a b.txt"), "1");
        DotNetFile.WriteAllText(Path.Combine(_folder, "日本語.recording"), "2");
        _ = Directory.CreateDirectory(Path.Combine(_folder, "folder"));
        var names = new byte[256];

        var listed = File.ListFiles(FileFolder.System, FolderBytes, names);

        Assert.False(listed.IsError);
        var text = Encoding.UTF8.GetString(names, 0, listed.Value);
        Assert.True(text is "a b.txt\0日本語.recording\0" or "日本語.recording\0a b.txt\0", text);
    }

    [Fact]
    public void GivenAnEmptyFolder_WhenItIsListed_ThenThereAreNoNames()
    {
        var listed = File.ListFiles(FileFolder.System, FolderBytes, new byte[16]);

        Assert.False(listed.IsError);
        Assert.Equal(0, listed.Value);
    }

    [Fact]
    public void GivenAMissingFolder_WhenItIsListed_ThenItIsMissing()
    {
        var missing = Encoding.UTF8.GetBytes(Path.Combine(_folder, "missing"));

        Assert.Equal(ErrorCode.FileMissing, File.ListFiles(FileFolder.System, missing, new byte[16]).Error.Code);
    }

    [Fact]
    public void GivenAPathThatIsNotOne_WhenItIsListed_ThenItIsUnreadable()
    {
        Assert.Equal(ErrorCode.FileUnreadable, File.ListFiles(FileFolder.System, default, new byte[16]).Error.Code);
    }

    [Theory]
    [InlineData(File.MaximumPathLength, ErrorCode.FileMissing)]
    [InlineData(File.MaximumPathLength + 1, ErrorCode.FileUnreadable)]
    public void WhenAFolderWithALongPathIsListed_ThenOnlyOneThatFitsIsLookedFor(int length, ErrorCode code)
    {
        var path = new byte[length];
        path.AsSpan().Fill((byte)'a');

        Assert.Equal(code, File.ListFiles(FileFolder.System, path, new byte[16]).Error.Code);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void GivenAFileWithANameOfFiveBytes_WhenItIsListed_ThenItsNameAndTheZeroHaveToFit(int size, bool isError)
    {
        DotNetFile.WriteAllText(Path.Combine(_folder, "a.txt"), string.Empty);
        var names = new byte[size + 1];
        names[size] = 7;

        var listed = File.ListFiles(FileFolder.System, FolderBytes, names.AsSpan(0, size));

        Assert.Equal(isError, listed.IsError);
        Assert.Equal(isError ? ErrorCode.OutOfRange : ErrorCode.None, listed.Error.Code);
        Assert.Equal(7, names[size]);
    }

    [Fact]
    public void GivenALongNameAndShortOnes_WhenOnlyTheShortOnesFit_ThenItIsOutOfRange()
    {
        const int ShortCount = 50;
        for (var i = 0; i < ShortCount; i++)
        {
            DotNetFile.WriteAllText(Path.Combine(_folder, $"{i:D2}"), string.Empty);
        }

        DotNetFile.WriteAllText(Path.Combine(_folder, new string('x', 100)), string.Empty);

        var listed = File.ListFiles(FileFolder.System, FolderBytes, new byte[ShortCount * 3]);

        Assert.Equal(ErrorCode.OutOfRange, listed.Error.Code);
    }
}
