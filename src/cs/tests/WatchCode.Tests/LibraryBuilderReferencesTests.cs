// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

public sealed class LibraryBuilderReferencesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("watchcode-tests-").FullName;
    private readonly GameProject _game;
    private readonly LibraryBuilder _builder;
    private DateTime _time = new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
    private string[] _arguments = [];
    private bool _isGameOnly;
    private bool _isFailing;

    public LibraryBuilderReferencesTests()
    {
        Save("Game/Game.csproj");
        Save("Game/Game.cs");
        Save("Engine/Engine.cs");
        Save("Engine/Parts/Part.cs");
        _game = GetGame(false);
        _ = Directory.CreateDirectory(_game.LibrariesFolder);
        _builder = new LibraryBuilder(_game, Build);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void WhenTheLibrariesAreBuiltFirst_ThenTheReferencesAreToo()
    {
        Assert.False(IsBuildGameOnly());
    }

    [Fact]
    public void GivenBuiltReferences_WhenTheGamesCodeChanges_ThenOnlyTheGameIsBuilt()
    {
        _ = _builder.Build();

        Save("Game/Game.cs");
        Save("Game/New.cs");

        Assert.True(IsBuildGameOnly());
    }

    [Theory]
    [InlineData("Engine/Engine.cs")]
    [InlineData("Engine/Parts/Part.cs")]
    [InlineData("Engine/Parts/New.cs")]
    [InlineData("Engine/Engine.csproj")]
    [InlineData("Game/Game.csproj")]
    public void GivenBuiltReferences_WhenAReferenceOrAProjectIsSaved_ThenTheReferencesAreBuiltOnce(string file)
    {
        _ = _builder.Build();

        Save(file);

        Assert.False(IsBuildGameOnly());
        Assert.True(IsBuildGameOnly());
    }

    [Fact]
    public void GivenBuiltReferences_WhenAReferencesFileIsDeleted_ThenTheReferencesAreBuilt()
    {
        _ = _builder.Build();

        File.Delete(GetPath("Engine/Parts/Part.cs"));

        Assert.False(IsBuildGameOnly());
    }

    [Fact]
    public void GivenReferencesThatFailedToBuild_WhenTheyAreAsTheyWereBefore_ThenTheyAreBuiltAgain()
    {
        _ = _builder.Build();
        var time = File.GetLastWriteTimeUtc(GetPath("Engine/Engine.cs"));
        Save("Engine/Engine.cs");
        _isFailing = true;
        _ = _builder.Build();
        _isFailing = false;

        File.SetLastWriteTimeUtc(GetPath("Engine/Engine.cs"), time);

        Assert.False(IsBuildGameOnly());
    }

    [Fact]
    public void GivenReferencesThatFailedToBuild_WhenNothingChanges_ThenTheyAreBuiltAgain()
    {
        _isFailing = true;
        _ = _builder.Build();
        _isFailing = false;

        Assert.False(IsBuildGameOnly());
    }

    [Fact]
    public void GivenBuiltReferences_WhenTheirFolderIsGone_ThenTheReferencesAreBuilt()
    {
        _ = _builder.Build();

        Directory.Delete(GetPath("Engine"), true);

        Assert.False(IsBuildGameOnly());
    }

    [Fact]
    public void GivenAGameWithAPlugin_WhenTheGamesCodeChanges_ThenTheReferencesAreBuilt()
    {
        var builder = new LibraryBuilder(GetGame(true), Build);
        _ = builder.Build();

        Save("Game/Game.cs");
        _ = builder.Build();

        Assert.False(_isGameOnly);
    }

    [Fact]
    public void WhenOnlyTheGameIsBuilt_ThenItsBuildHasTheGamesOptions()
    {
        _ = _builder.Build();

        Assert.True(IsBuildGameOnly());
        Assert.Contains("-p:IsSample=true", _arguments);
    }

    [Fact]
    public void GivenAGameThatFailedToBuildAlone_WhenItIsFixed_ThenOnlyTheGameIsBuilt()
    {
        _ = _builder.Build();
        _isFailing = true;
        _ = _builder.Build();
        _isFailing = false;

        Save("Game/Game.cs");

        Assert.True(IsBuildGameOnly());
    }

    [Fact]
    public void WhenAReferenceIsSavedDuringItsBuild_ThenItIsBuiltAgain()
    {
        var builder = new LibraryBuilder(_game, BuildAndSave);

        _ = builder.Build();
        _ = builder.Build();

        Assert.False(_isGameOnly);
    }

    private bool IsBuildGameOnly()
    {
        _ = _builder.Build();
        return _isGameOnly;
    }

    private bool Build(IEnumerable<string> arguments, out string output)
    {
        _arguments = [.. arguments];
        _isGameOnly = _arguments.Contains("-p:BuildProjectReferences=false");
        output = string.Empty;
        return !_isFailing;
    }

    private bool BuildAndSave(IEnumerable<string> arguments, out string output)
    {
        Save("Engine/Engine.cs");
        return Build(arguments, out output);
    }

    private GameProject GetGame(bool hasPlugins)
    {
        return new GameProject
        {
            ProjectPath = GetPath("Game/Game.csproj"),
            BuildOptions = ["-p:IsSample=true"],
            CodeFolders = [],
            ReferenceFolders = [GetPath("Engine")],
            HasPlugins = hasPlugins,
            LibrariesFolder = GetPath("out/Plugins")
        };
    }

    private void Save(string file)
    {
        var path = GetPath(file);
        _time = _time.AddSeconds(1);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Empty);
        File.SetLastWriteTimeUtc(path, _time);
    }

    private string GetPath(string file)
    {
        return Path.GetFullPath(Path.Combine(_folder, file));
    }
}
