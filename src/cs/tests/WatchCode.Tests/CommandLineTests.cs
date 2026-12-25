// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

public sealed class CommandLineTests
{
    [Fact]
    public void WhenNoFolderIsGiven_ThenThatIsMisuse()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run([]));
    }

    [Fact]
    public void GivenAFolderThatIsNotThere_WhenItIsWatched_ThenThatIsMisuse()
    {
        Assert.Equal(CommandLine.Misused, CommandLine.Run([Path.Combine(Path.GetTempPath(), "dna-no-such-folder")]));
    }

    [Fact]
    public void GivenAFolderWithTwoProjects_WhenItIsWatched_ThenThatIsMisuse()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        File.WriteAllText(Path.Combine(folder.FullName, "A.csproj"), string.Empty);
        File.WriteAllText(Path.Combine(folder.FullName, "B.csproj"), string.Empty);

        var exitCode = CommandLine.Run([folder.FullName]);
        folder.Delete(true);

        Assert.Equal(CommandLine.Misused, exitCode);
    }
}
