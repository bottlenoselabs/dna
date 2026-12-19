// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

public sealed class CookerTests : IDisposable
{
    private const string Dot = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M8 8h0" fill="none" stroke="black" stroke-width="2" stroke-linecap="round"/></svg>""";

    private const string Characters = "{\"characters\": \"Ab1\"}";

    private static readonly string DnaFont = Path.Combine(Cooker.DnaAssetsFolder, "Ui", "IBMPlexMono-Regular.ttf");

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

    [Fact]
    public void AFontCooksIntoOneFileWithItsNameFromItsSettingsAndItsOutlines()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Fonts")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "Game.ttf"));
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["Game.font"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "Fonts")).Select(Path.GetFileName));
        Assert.Equal(["IBMPlexMono-Regular.font", "IBMPlexSans-Regular.font", "IBMPlexSans-SemiBold.font", "Ui.icons", "Ui.shader"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "Dna", "Ui")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AFontIsCookedAgainOnlyAfterItsSettingsOrItsOutlinesChange()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "Game.ttf"));
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Game.font");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.Equal(later, File.GetLastWriteTimeUtc(cookedPath));

        File.SetLastWriteTimeUtc(Path.Combine(fontFolder, "Game.ttf"), later.AddMinutes(1));
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void AFontWithoutSettingsFailsTheCook()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.Copy(DnaFont, Path.Combine(fontFolder, "Game.ttf"));

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "Game.ttf")));
    }

    [Fact]
    public void AFontThatCantBeCookedFailsTheCook()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), Characters);
        File.WriteAllText(Path.Combine(fontFolder, "Game.ttf"), "Not a font.");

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
