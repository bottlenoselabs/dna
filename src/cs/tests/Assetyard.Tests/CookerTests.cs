// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

public sealed class CookerTests : IDisposable
{
    private const string Dot = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M8 8h0" fill="none" stroke="black" stroke-width="2" stroke-linecap="round"/></svg>""";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void AFolderOfIconsCooksIntoOneFileWithItsName()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Ui", "Game.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), Dot);
        File.WriteAllText(Path.Combine(iconFolder, "README.md"), "Not an icon.");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Ui", "Game.icons");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.True(File.Exists(cookedPath));
        Assert.True(File.Exists(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Dna", "Ui", "Ui.icons")));
    }

    [Fact]
    public void IconsThatDidntChangeArentCookedAgain()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Game.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), Dot);
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Game.icons");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var longAgo = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void AnIconThatCantBeReadFailsTheCook()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Game.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), "Not an icon.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    private CookOptions CreateOptions()
    {
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc"
        };
    }
}
