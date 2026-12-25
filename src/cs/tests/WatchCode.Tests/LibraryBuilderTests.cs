// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

public sealed class LibraryBuilderTests
{
    private static readonly Dictionary<string, string> Before = new() { ["Dna.Editor"] = "1", ["Game"] = "1" };

    [Fact]
    public void OnlyTheLibrariesThatChangedAreNamed()
    {
        var after = new Dictionary<string, string>(Before) { ["Game"] = "2" };

        Assert.Equal("Built Game in 3.5s.", LibraryBuilder.Describe(LibraryBuilder.GetChanged(Before, after), TimeSpan.FromSeconds(3.5)));
    }

    [Fact]
    public void ABuildThatChangesNoLibrarySaysWhatToDo()
    {
        Assert.Contains("build the whole game", LibraryBuilder.Describe(LibraryBuilder.GetChanged(Before, Before), TimeSpan.Zero), StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstBuildNamesEachLibrary()
    {
        Assert.Equal("Built Dna.Editor and Game in 1.0s.", LibraryBuilder.Describe(LibraryBuilder.GetChanged(new Dictionary<string, string>(), Before), TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void ALibrarysBuildIsReadFromItsTextFile()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        File.WriteAllText(Path.Combine(folder.FullName, "Game.txt"), "1");
        File.WriteAllText(Path.Combine(folder.FullName, "Game.1.dylib"), "library");

        var builds = LibraryBuilder.ReadBuilds(folder.FullName);
        folder.Delete(true);

        Assert.Equal(new Dictionary<string, string> { ["Game"] = "1" }, builds);
    }

    [Fact]
    public void EachErrorIsShownOnce()
    {
        const string Error = "A.cs(1,2): error CS0103: The name 'oops' does not exist";

        Assert.Equal([Error], LibraryBuilder.ReadErrors($"{Error}\n\nBuild FAILED.\n\n  {Error}\n    1 Error(s)\n"));
    }

    [Fact]
    public void ABuildThatFailsLeavesItsErrorsForTheEditor()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        var game = new GameProject
        {
            ProjectPath = Path.Combine(folder.FullName, "Missing.csproj"),
            BuildOptions = [],
            CodeFolders = [],
            LibrariesFolder = Path.Combine(folder.FullName, "Plugins")
        };

        _ = LibraryBuilder.Build(game);
        var lines = File.ReadAllLines(game.CodeStatePath);
        folder.Delete(true);

        Assert.Equal("Failed", lines[0]);
        Assert.Contains("\tMSBUILD\tMSB1009: ", Assert.Single(lines[1..]), StringComparison.Ordinal);
    }

    [Fact]
    public void ABuildThatFailsWithoutAnErrorShowsAllOfIt()
    {
        Assert.Equal(["It stopped."], LibraryBuilder.ReadErrors("It stopped."));
    }

    [Fact]
    public void AGameThatWasntBuiltYetHasNoBuilds()
    {
        Assert.Empty(LibraryBuilder.ReadBuilds(Path.Combine(Path.GetTempPath(), "dna-no-such-folder")));
    }
}
