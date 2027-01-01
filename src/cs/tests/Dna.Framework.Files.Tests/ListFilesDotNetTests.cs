// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ListFilesDotNetTests
{
    [Fact]
    public void GivenLinksToAFileAndAFolder_WhenTheyAreListed_ThenOnlyTheLinkToTheFileIs()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows needs a right to make links.");
        var folder = Directory.CreateTempSubdirectory("dna-links-");
        var target = Directory.CreateTempSubdirectory("dna-target-");
        var file = Path.Combine(target.FullName, "file");
        DotNetFile.WriteAllText(file, string.Empty);
        _ = DotNetFile.CreateSymbolicLink(Path.Combine(folder.FullName, "to-file"), file);
        _ = Directory.CreateSymbolicLink(Path.Combine(folder.FullName, "to-folder"), target.FullName);
        var names = new byte[64];

        var listed = File.ListFiles(FileFolder.System, Encoding.UTF8.GetBytes(folder.FullName), names);
        folder.Delete(true);
        target.Delete(true);

        Assert.Equal("to-file\0", Encoding.UTF8.GetString(names, 0, listed.Value));
    }

    [Fact]
    public void WhenAFolderIsListedManyTimes_ThenItIsClosedEachTime()
    {
        const int Count = 200;
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no /dev/fd.");
        var folder = Directory.CreateTempSubdirectory("dna-many-");
        var path = Encoding.UTF8.GetBytes(folder.FullName);
        var before = Directory.GetFileSystemEntries("/dev/fd").Length;

        for (var i = 0; i < Count; i++)
        {
            _ = File.ListFiles(FileFolder.System, path, new byte[1]);
        }

        var after = Directory.GetFileSystemEntries("/dev/fd").Length;
        folder.Delete();
        Assert.InRange(after - before, -Count, Count / 2);
    }
}
