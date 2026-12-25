// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class FilesDotNetTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-file-" + Guid.NewGuid().ToString("N") + ".txt");

    public FilesDotNetTests()
    {
        TestMemory.InitializeShared();
        LogMessages.Capture();
    }

    private string WritingPath => _path + ".writing";

    private byte[] PathBytes => Encoding.UTF8.GetBytes(_path);

    public void Dispose()
    {
        LogMessages.Release();
        File.Delete(_path);
    }

    [Fact]
    public void AReadOnlyFileIsntReplaced()
    {
        File.WriteAllText(_path, "Old");
        File.SetAttributes(_path, FileAttributes.ReadOnly);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);
        File.SetAttributes(_path, FileAttributes.Normal);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", File.ReadAllText(_path));
        Assert.False(File.Exists(WritingPath));
    }

    [Theory]
    [InlineData("/dev/full")]
    [InlineData("/dev/null")]
    public void AFileThatCantBeWrittenOrFlushedKeepsItsText(string device)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only Linux has a device that can't be written and one that can't be flushed.");
        File.WriteAllText(_path, "Old");
        _ = File.CreateSymbolicLink(WritingPath, device);

        var replaced = Files.Replace(FileFolder.System, PathBytes, "New"u8);

        Assert.Equal(ErrorCode.FileUnwritable, replaced.Error.Code);
        Assert.Equal("Old", File.ReadAllText(_path));
        Assert.False(File.Exists(WritingPath));
    }
}
