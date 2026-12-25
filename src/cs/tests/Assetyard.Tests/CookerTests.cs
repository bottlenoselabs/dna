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
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "ui", "game.icons");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.True(File.Exists(cookedPath));
    }

    [Fact]
    public void IconsAreCookedAgainOnlyAfterOneChangesOrIsRenamed()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Game.icons")).FullName;
        var iconPath = Path.Combine(iconFolder, "dot.svg");
        File.WriteAllText(iconPath, Dot);
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "game.icons");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(cookedPath));

        File.WriteAllText(iconPath, Dot.Replace("M8 8", "M4 4", StringComparison.Ordinal));
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(cookedPath));

        File.SetLastWriteTimeUtc(cookedPath, longAgo);
        File.Move(iconPath, Path.Combine(iconFolder, "spot.svg"));
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void AFileThatsSavedDuringItsCookIsCookedAgain()
    {
        var rawPath = Path.Combine(_folder.FullName, "raw");
        var cookedPath = Path.Combine(_folder.FullName, "cooked");
        File.WriteAllText(rawPath, "1");
        var cookedCount = 0;
        var hash = Cooker.CookIfChanged(
            () => [rawPath],
            cookedPath,
            null,
            writingPath =>
            {
                File.Copy(rawPath, writingPath);
                File.WriteAllText(rawPath, "2");
                return true;
            },
            ref cookedCount);

        _ = Cooker.CookIfChanged(
            () => [rawPath],
            cookedPath,
            hash,
            writingPath =>
            {
                File.Copy(rawPath, writingPath);
                return true;
            },
            ref cookedCount);

        Assert.Equal(2, cookedCount);
        Assert.Equal("2", File.ReadAllText(cookedPath));
    }

    [Fact]
    public void AFileIsCookedAgainWhenACookStoppedBeforeItWroteTheListAndTheFileIsPutBack()
    {
        var rawPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName, "a.txt");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None");
        File.WriteAllText(rawPath, "1");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        File.WriteAllText(Path.Combine(cookedFolder, "a.txt"), "2");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal("1", File.ReadAllText(Path.Combine(cookedFolder, "a.txt")));
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public void AFileThatCantBeOpenedFailsWithoutStoppingTheCook(Type exception)
    {
        var cookedCount = 0;

        var hash = Cooker.CookIfChanged(
            () => throw (Exception)Activator.CreateInstance(exception)!,
            Path.Combine(_folder.FullName, "cooked"),
            null,
            static _ => true,
            ref cookedCount);

        Assert.Empty(hash);
        Assert.Equal(0, cookedCount);
        Assert.Contains("couldn't be cooked", Assert.Single(CookProblems.Take(_folder.FullName)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(GpuApi.Metal)]
    [InlineData(GpuApi.Vulkan)]
    [InlineData(GpuApi.WebGpu)]
    internal void AShaderIsCookedAgainWhenTheFileItIncludesChanges(GpuApi gpuApi)
    {
        var paths = Cooker.GetPathsToHash("a.slang", RawAssetKind.Shader, gpuApi);

        Assert.Equal(["a.slang", ShaderCooker.GetIncludePath(gpuApi)], paths);
        Assert.True(File.Exists(paths[1]));
    }

    [Fact]
    public void DnasOwnAssetsArentCookedAgainWhenTheyDidntChange()
    {
        _ = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw"));
        var dnaFolder = _folder.CreateSubdirectory("Dna").FullName;
        File.WriteAllText(Path.Combine(dnaFolder, "own.txt"), "1");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "dna", "own.txt");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(dnaFolder)));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(dnaFolder)));

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void ACookThatIsStoppedLeavesTheCookedFileAsItWas()
    {
        var cookedPath = Path.Combine(_folder.FullName, "cooked");
        File.WriteAllText(cookedPath, "1");

        _ = Assert.Throws<IOException>(() => Cooker.CookAndReplace(cookedPath, writingPath =>
        {
            File.WriteAllText(writingPath, "Half of 2");
            throw new IOException();
        }));

        Assert.Equal("1", File.ReadAllText(cookedPath));
    }

    [Fact]
    public void WhatAStoppedCookLeftIsRemoved()
    {
        File.WriteAllText(Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName, "a.txt"), "1");
        var leftPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Cooked", "None")).FullName, "b.txt.writing");
        File.WriteAllText(leftPath, "Half of 2");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(leftPath));
    }

    [Fact]
    public void AFileIsCookedAgainWhenAnotherOneReplacesItEvenIfThatIsOlder()
    {
        var rawPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName, "a.txt");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "a.txt");
        var now = DateTime.UtcNow;
        File.WriteAllText(rawPath, "1");
        File.SetLastWriteTimeUtc(rawPath, now.AddDays(-1));
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        File.WriteAllText(rawPath, "2");
        File.SetLastWriteTimeUtc(rawPath, now.AddDays(-2));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal("2", File.ReadAllText(cookedPath));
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

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(Cooker.DnaAssetsFolder)));

        Assert.Equal(["game.font"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "fonts")).Select(Path.GetFileName));
        Assert.Equal(["ibmplexmono-regular.font", "ibmplexsans-regular.font", "ibmplexsans-semibold.font", "ui.icons", "ui.shader"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "dna", "ui")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AFontIsCookedAgainOnlyAfterItsSettingsOrItsOutlinesChange()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "Game.ttf"));
        var cookedPath = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "game.font");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.Equal(later, File.GetLastWriteTimeUtc(cookedPath));

        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), "{\"characters\": \"Ab12\"}");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));

        File.SetLastWriteTimeUtc(cookedPath, later);
        File.Copy(DnaFont.Replace("Mono", "Sans", StringComparison.Ordinal), Path.Combine(fontFolder, "Game.ttf"), true);
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void AFontWithoutSettingsFailsTheCook()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.Copy(DnaFont, Path.Combine(fontFolder, "Game.ttf"));

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "game.ttf")));
    }

    [Fact]
    public void AFontThatCantBeCookedFailsTheCook()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "Game.font.json"), Characters);
        File.WriteAllText(Path.Combine(fontFolder, "Game.ttf"), "Not a font.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void AnImageCooksIntoItsSizeAndItsPixels()
    {
        var imageFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Images")).FullName;
        var header = PngWriter.CreateHeader(1, 2, 8, 2);
        File.WriteAllBytes(Path.Combine(imageFolder, "Dot.png"), PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3, 0, 4, 5, 6))));
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "images");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["dot.texture"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        Assert.Equal([1, 0, 0, 0, 2, 0, 0, 0, 1, 2, 3, 255, 4, 5, 6, 255], File.ReadAllBytes(Path.Combine(cookedFolder, "dot.texture")));
    }

    [Fact]
    public void AnImageThatCantBeReadFailsTheCookAndKeepsItsCookedFile()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        var cookedFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Cooked", "None")).FullName;
        var cookedPath = Path.Combine(cookedFolder, "dot.texture");
        File.WriteAllText(cookedPath, "From before.");
        File.SetLastWriteTimeUtc(cookedPath, DateTime.UtcNow.AddMinutes(-1));
        File.WriteAllText(Path.Combine(rawFolder, "Dot.png"), "Not an image.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.Equal("From before.", File.ReadAllText(cookedPath));
    }

    [Fact]
    public void TwoFilesThatCookIntoTheSameNameFailTheCookAndAreBothNamed()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        var header = PngWriter.CreateHeader(1, 1, 8, 2);
        File.WriteAllBytes(Path.Combine(rawFolder, "GRASS.png"), PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3))));
        File.WriteAllText(Path.Combine(rawFolder, "grass.texture"), "Another.");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        var problem = File.ReadAllLines(Path.Combine(cookedFolder, CookedAssetList.FileName)).Single(line => line.StartsWith("grass.texture\t", StringComparison.Ordinal));
        Assert.Contains("'grass.texture' and 'GRASS.png' both cook into", problem, StringComparison.Ordinal);
        Assert.Equal([1, 0, 0, 0, 1, 0, 0, 0, 1, 2, 3, 255], File.ReadAllBytes(Path.Combine(cookedFolder, "grass.texture")));
    }

    [Fact]
    public void AFileIsCookedOnceTheOneThatTookItsNameIsGone()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        var takingPath = Path.Combine(rawFolder, "Grass.png");
        var header = PngWriter.CreateHeader(1, 1, 8, 2);
        File.WriteAllText(Path.Combine(rawFolder, "Grass.texture"), "Another.");
        File.WriteAllBytes(takingPath, PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3))));
        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
        File.Delete(takingPath);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal("Another.", File.ReadAllText(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "grass.texture")));
    }

    [Fact]
    public void AGamesIconsCantTakeTheNameOfDnasOwn()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "DNA", "Own.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), Dot);
        var dnaIconFolder = _folder.CreateSubdirectory(Path.Combine("Dna", "Own.icons")).FullName;
        File.WriteAllText(Path.Combine(dnaIconFolder, "dot.svg"), Dot);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions(Path.Combine(_folder.FullName, "Dna"))));
    }

    [Fact]
    public void AFileThatsStillBeingWrittenIsntCooked()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "Hills.map2d.json.writing"), "{");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", "hills.map2d.json.writing")));
    }

    [Fact]
    public void OnlyTheLettersAToZAreCookedToLowerCase()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "AZ_É.TXT"), "Hello");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var list = File.ReadAllText(Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None", CookedAssetList.FileName));
        Assert.StartsWith("AZ_É.TXT\taz_É.txt\t", list, StringComparison.Ordinal);
    }

    [Fact]
    public void FilesCookedBeforeNamesWereLowerCaseAreCookedAgainUnderTheirNewNames()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "Texts")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "Hello.txt"), "Hello");
        var lowerCaseRawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "Assets", "Raw", "words")).FullName;
        File.WriteAllText(Path.Combine(lowerCaseRawFolder, "World.txt"), "World");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "Assets", "Cooked", "None");
        var oldFolder = Directory.CreateDirectory(Path.Combine(cookedFolder, "Texts")).FullName;
        File.WriteAllText(Path.Combine(oldFolder, "Hello.txt"), "Hello");
        var lowerCaseFolder = Directory.CreateDirectory(Path.Combine(cookedFolder, "words")).FullName;
        File.WriteAllText(Path.Combine(lowerCaseFolder, "World.txt"), "World");
        File.WriteAllText(Path.Combine(cookedFolder, "Old.txt"), "Old");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var names = Directory.EnumerateFileSystemEntries(cookedFolder, "*", SearchOption.AllDirectories).Select(Path.GetFileName);
        Assert.Equal([CookedAssetList.FileName, "hello.txt", "texts", "words", "world.txt"], names.Order(StringComparer.Ordinal));
    }

    private CookOptions CreateOptions(string? dnaAssetsFolder = null)
    {
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc",
            DnaAssetsFolder = dnaAssetsFolder
        };
    }
}
