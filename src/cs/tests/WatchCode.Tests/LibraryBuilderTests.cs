// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

public sealed class LibraryBuilderTests
{
    private static readonly Dictionary<string, string> Before = new() { ["Game"] = "1", ["Sample.Plugin"] = "1" };

    [Fact]
    public void WhenABuildChangesALibrary_ThenOnlyThatOneIsNamed()
    {
        var after = new Dictionary<string, string>(Before) { ["Game"] = "2" };

        Assert.Equal("Built Game in 3.5s.", LibraryBuilder.Describe(LibraryBuilder.GetChanged(Before, after), TimeSpan.FromSeconds(3.5)));
    }

    [Fact]
    public void WhenABuildChangesNoLibrary_ThenItSaysWhatToDo()
    {
        Assert.Contains("build the whole game", LibraryBuilder.Describe(LibraryBuilder.GetChanged(Before, Before), TimeSpan.Zero), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoBuildBefore_WhenTheLibrariesAreBuilt_ThenEachIsNamed()
    {
        Assert.Equal("Built Game and Sample.Plugin in 1.0s.", LibraryBuilder.Describe(LibraryBuilder.GetChanged(new Dictionary<string, string>(), Before), TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void GivenALibraryWithATextFile_WhenTheBuildsAreRead_ThenItsBuildIsFromTheTextFile()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        File.WriteAllText(Path.Combine(folder.FullName, "Game.txt"), "1");
        File.WriteAllText(Path.Combine(folder.FullName, "Game.1.dylib"), "library");

        var builds = LibraryBuilder.ReadBuilds(folder.FullName);
        folder.Delete(true);

        Assert.Equal(new Dictionary<string, string> { ["Game"] = "1" }, builds);
    }

    [Fact]
    public void GivenABuildThatHasAnErrorTwice_WhenItsErrorsAreRead_ThenTheErrorIsThereOnce()
    {
        const string Error = "A.cs(1,2): error CS0103: The name 'oops' does not exist";

        Assert.Equal([Error], LibraryBuilder.ReadErrors($"{Error}\n\nBuild FAILED.\n\n  {Error}\n    1 Error(s)\n"));
    }

    [Fact]
    public void WhenABuildFails_ThenItsErrorsAreLeftForTheEditor()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        var game = new GameProject
        {
            ProjectPath = Path.Combine(folder.FullName, "Missing.csproj"),
            BuildOptions = [],
            CodeFolders = [],
            ReferenceFolders = [],
            LibrariesFolder = Path.Combine(folder.FullName, "Plugins")
        };

        _ = new LibraryBuilder(game, Dotnet.TryRead).Build();
        var lines = File.ReadAllLines(game.CodeStatePath);
        folder.Delete(true);

        Assert.Equal("Failed", lines[0]);
        Assert.Contains("\tMSBUILD\tMSB1009: ", Assert.Single(lines[1..]), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenABuildThatFailedWithoutAnError_WhenItsErrorsAreRead_ThenTheyAreAllOfItsText()
    {
        Assert.Equal(["It stopped."], LibraryBuilder.ReadErrors("It stopped."));
    }

    [Fact]
    public void GivenAGameThatWasNotBuiltYet_WhenItsBuildsAreRead_ThenThereAreNone()
    {
        Assert.Empty(LibraryBuilder.ReadBuilds(Path.Combine(Path.GetTempPath(), "dna-no-such-folder")));
    }
}
