// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.Json;

namespace bottlenoselabs.WatchCode.Tests;

public sealed class GameProjectTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "dna"));

    [Fact]
    public void TheCodeOfTheGameItsEngineAndItsPluginsIsWatched()
    {
        var game = Parse("true", ["Engine2D/Dna.Engine2D.csproj", "Dna.Framework/Dna.Framework.csproj", "Editor/Dna.Editor.csproj"], ["Editor/Dna.Editor.csproj"]);

        Assert.Equal([GetPath("Game"), GetPath("Engine2D"), GetPath("Editor")], game!.CodeFolders);
        Assert.Equal(GetPath("out/osx-arm64/Plugins"), Path.GetFullPath(game.LibrariesFolder));
    }

    [Fact]
    public void AnalyzersArentWatched()
    {
        var evaluation = GetEvaluation("true", ["Rules/Rules.csproj"], []).Replace("\"OutputItemType\":\"\"", "\"OutputItemType\":\"Analyzer\"", StringComparison.Ordinal);

        Assert.Equal([GetPath("Game")], GameProject.Parse(GetPath("Game/Game.csproj"), [], evaluation)!.CodeFolders);
    }

    [Fact]
    public void AGameWithOnlyAPluginHasALibrary()
    {
        Assert.NotNull(Parse(string.Empty, [], ["Editor/Dna.Editor.csproj"]));
        Assert.Null(Parse(string.Empty, ["Dna.Framework/Dna.Framework.csproj"], []));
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
