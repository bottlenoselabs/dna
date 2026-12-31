// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.Json;

namespace bottlenoselabs.WatchCode.Tests;

public sealed class GameProjectTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "dna"));

    [Fact]
    public void WhenAGamesProjectIsRead_ThenTheCodeOfTheGameItsEngineAndItsPluginsIsWatched()
    {
        var game = Parse("true", ["Engine2D/Dna.Engine2D.csproj", "Dna.Framework.App/Dna.Framework.App.csproj", "Sample/Sample.Plugin.csproj"], ["Sample/Sample.Plugin.csproj"]);

        Assert.Equal([GetPath("Game"), GetPath("Engine2D"), GetPath("Sample")], game!.CodeFolders);
        Assert.Equal(GetPath("out/osx-arm64/Plugins"), Path.GetFullPath(game.LibrariesFolder));
    }

    [Fact]
    public void GivenAGameWithAnAnalyzer_WhenItsProjectIsRead_ThenTheAnalyzerIsNotWatched()
    {
        var evaluation = GetEvaluation("true", ["Rules/Rules.csproj"], []).Replace("\"OutputItemType\":\"\"", "\"OutputItemType\":\"Analyzer\"", StringComparison.Ordinal);

        Assert.Equal([GetPath("Game")], GameProject.Parse(GetPath("Game/Game.csproj"), [], evaluation)!.CodeFolders);
    }

    [Fact]
    public void WhenAGamesProjectIsRead_ThenItsReferencesAreItsEngineItsPluginsAndAllOfTheFramework()
    {
        var game = Parse("true", ["Engine2D/Dna.Engine2D.csproj", "framework/Dna.Framework.App/Dna.Framework.App.csproj", "Sample/Sample.Plugin.csproj"], ["Sample/Sample.Plugin.csproj"]);

        Assert.Equal([GetPath("Engine2D"), GetPath("framework"), GetPath("Sample")], game!.ReferenceFolders);
    }

    [Fact]
    public void GivenAGameWithOnlyAPlugin_WhenItsProjectIsRead_ThenItHasPlugins()
    {
        Assert.True(Parse(string.Empty, [], ["Sample/Sample.Plugin.csproj"])!.HasPlugins);
    }

    [Fact]
    public void GivenAGameWithOnlyItsOwnLibrary_WhenItsProjectIsRead_ThenItHasNoPlugins()
    {
        Assert.False(Parse("true", ["Dna.Framework.App/Dna.Framework.App.csproj"], [])!.HasPlugins);
    }

    [Fact]
    public void GivenAGameWithoutAPluginOrALibrary_WhenItsProjectIsRead_ThenThereIsNoGameToWatch()
    {
        Assert.Null(Parse(string.Empty, ["Dna.Framework.App/Dna.Framework.App.csproj"], []));
    }

    [Fact]
    public void WhenAStateIsWrittenWhileTheFileIsRead_ThenTheStatesAfterItAreStillWritten()
    {
        var folder = Directory.CreateTempSubdirectory("watchcode-tests-");
        var game = new GameProject
        {
            ProjectPath = string.Empty,
            BuildOptions = [],
            CodeFolders = [],
            ReferenceFolders = [],
            LibrariesFolder = Path.Combine(folder.FullName, "Plugins")
        };
        var path = Path.Combine(folder.FullName, "CodeState.txt");

        game.WriteCodeState(CodeState.Building);
        var building = File.ReadAllText(path);
        using (File.OpenRead(path))
        {
            game.WriteCodeState(CodeState.Unchanged);
        }

        game.WriteCodeState(CodeState.Unchanged);
        var unchanged = File.ReadAllText(path);
        var error = new CodeError("A.cs:1", "CS0103: oops");
        game.WriteCodeErrors(new DateTime(2026, 12, 25, 21, 8, 7), [error, error, new CodeError(string.Empty, "It stopped.")]);
        var failed = File.ReadAllText(path);
        var files = Directory.GetFiles(folder.FullName);
        folder.Delete(true);

        Assert.Equal("Building", building);
        Assert.Equal("Unchanged", unchanged);
        Assert.Equal("Failed\n21:08:07.000\tA.cs:1\tCS0103: oops\n21:08:07.000\t\tIt stopped.", failed);
        Assert.Equal([path], files);
    }

    private static GameProject? Parse(
        string isEnabledGameLibrary,
        string[] references,
        string[] plugins)
    {
        return GameProject.Parse(GetPath("Game/Game.csproj"), [], GetEvaluation(isEnabledGameLibrary, references, plugins));
    }

    private static string GetEvaluation(
        string isEnabledGameLibrary,
        string[] references,
        string[] plugins)
    {
        var properties = new { OutDir = GetPath("out") + Path.DirectorySeparatorChar, ZeroTargetFolder = "osx-arm64/", IsEnabledGameLibrary = isEnabledGameLibrary };
        var items = new { ProjectReference = references.Select(GetItem), Plugin = plugins.Select(GetItem) };
        return JsonSerializer.Serialize(new { Properties = properties, Items = items });
    }

    private static object GetItem(string project)
    {
        return new { FullPath = GetPath(project), OutputItemType = string.Empty };
    }

    private static string GetPath(string path)
    {
        return Path.GetFullPath(Path.Combine(Root, path));
    }
}
