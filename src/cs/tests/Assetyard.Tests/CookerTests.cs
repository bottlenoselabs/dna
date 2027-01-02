// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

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
    public void WhenAFolderOfIconsIsCooked_ThenItIsOneFileWithItsName()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "ui", "game.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), Dot);
        File.WriteAllText(Path.Combine(iconFolder, "readme.md"), "Not an icon.");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "ui", "game.icons");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.True(File.Exists(cookedPath));
    }

    [Fact]
    public void WhenAnAssetWithAnOriginIsCooked_ThenItsOriginIsNot()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "first.txt"), "First");
        File.WriteAllText(Path.Combine(rawFolder, "first.origin.json"), "{}");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.True(File.Exists(Path.Combine(cookedFolder, "first.txt")));
        Assert.False(File.Exists(Path.Combine(cookedFolder, "first.origin.json")));
    }

    [Fact]
    public void GivenCookedIcons_WhenTheyAreCookedWithoutAChange_ThenTheyAreNotCookedAgain()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "game.icons")).FullName;
        var iconPath = Path.Combine(iconFolder, "dot.svg");
        File.WriteAllText(iconPath, Dot);
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.icons");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenCookedIcons_WhenOneChanges_ThenTheyAreCookedAgain()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "game.icons")).FullName;
        var iconPath = Path.Combine(iconFolder, "dot.svg");
        File.WriteAllText(iconPath, Dot);
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.icons");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);
        File.WriteAllText(iconPath, Dot.Replace("M8 8", "M4 4", StringComparison.Ordinal));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenCookedIcons_WhenOneIsRenamed_ThenTheyAreCookedAgain()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "game.icons")).FullName;
        var iconPath = Path.Combine(iconFolder, "dot.svg");
        File.WriteAllText(iconPath, Dot);
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.icons");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);
        File.Move(iconPath, Path.Combine(iconFolder, "spot.svg"));

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenAFileThatWasSavedDuringItsCook_WhenItIsCooked_ThenItIsCookedAgain()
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
    public void GivenACookedFileThatIsNotTheOneInTheList_WhenTheGameIsCooked_ThenTheFileIsCookedAgain()
    {
        var rawPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName, "a.txt");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");
        File.WriteAllText(rawPath, "1");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        File.WriteAllText(Path.Combine(cookedFolder, "a.txt"), "2");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal("1", File.ReadAllText(Path.Combine(cookedFolder, "a.txt")));
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public void GivenAFileThatCannotBeOpened_WhenItIsCooked_ThenItIsAProblemThatDoesNotStopTheCook(Type exception)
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
    [InlineData((int)GpuApi.Metal)]
    [InlineData((int)GpuApi.Vulkan)]
    [InlineData((int)GpuApi.WebGpu)]
    public void WhenThePathsToHashOfAShaderAreRead_ThenTheFileItIncludesIsOneOfThem(int api)
    {
        var gpuApi = (GpuApi)api;
        var paths = Cooker.GetPathsToHash("a.slang", RawAssetKind.Shader, gpuApi);

        Assert.Equal(["a.slang", ShaderCooker.GetIncludePath(gpuApi)], paths);
        Assert.True(File.Exists(paths[1]));
    }

    [Fact]
    public void GivenDnasOwnAssetsCooked_WhenTheyAreCookedWithoutAChange_ThenTheyAreNotCookedAgain()
    {
        _ = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw"));
        var dnaFolder = _folder.CreateSubdirectory("Dna").FullName;
        File.WriteAllText(Path.Combine(dnaFolder, "own.txt"), "1");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "dna", "own.txt");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(dnaFolder)));
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(cookedPath, longAgo);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(dnaFolder)));

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenACookedFile_WhenItsCookIsStopped_ThenTheCookedFileIsAsItWas()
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
    public void GivenAFileThatAStoppedCookLeft_WhenTheGameIsCooked_ThenItIsRemoved()
    {
        File.WriteAllText(Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName, "a.txt"), "1");
        var leftPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "assets", "cooked")).FullName, "b.txt.writing");
        File.WriteAllText(leftPath, "Half of 2");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(leftPath));
    }

    [Fact]
    public void GivenACookedFile_WhenAnOlderOneReplacesItsRawFile_ThenItIsCookedAgain()
    {
        var rawPath = Path.Combine(_folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName, "a.txt");
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "a.txt");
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
    public void GivenAnIconThatCannotBeRead_WhenItIsCooked_ThenTheCookFails()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "game.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), "Not an icon.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void GivenAFontsSettingsAndOutlines_WhenTheyAreCooked_ThenTheyAreOneFileWithTheirName()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "fonts")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "game.ttf"));
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(Cooker.DnaAssetsFolder)));

        Assert.Equal(["game.font"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "fonts")).Select(Path.GetFileName));
        Assert.Equal(["ibmplexmono-regular.font", "ibmplexsans-regular.font", "ibmplexsans-semibold.font", "ui.icons"], Directory.EnumerateFiles(Path.Combine(cookedFolder, "dna", "ui")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void GivenACookedFont_WhenItIsCookedWithoutAChange_ThenItIsNotCookedAgain()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "game.ttf"));
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.font");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenACookedFont_WhenItsSettingsChange_ThenItIsCookedAgain()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "game.ttf"));
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.font");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), "{\"characters\": \"Ab12\"}");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenACookedFont_WhenItsOutlinesChange_ThenItIsCookedAgain()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), Characters);
        File.Copy(DnaFont, Path.Combine(fontFolder, "game.ttf"));
        var cookedPath = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.font");
        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));
        var later = DateTime.UtcNow.AddMinutes(1);
        File.SetLastWriteTimeUtc(cookedPath, later);
        File.Copy(DnaFont.Replace("Mono", "Sans", StringComparison.Ordinal), Path.Combine(fontFolder, "game.ttf"), true);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.NotEqual(later, File.GetLastWriteTimeUtc(cookedPath));
    }

    [Fact]
    public void GivenAFontWithoutSettings_WhenItIsCooked_ThenTheCookFails()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.Copy(DnaFont, Path.Combine(fontFolder, "game.ttf"));

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "assets", "cooked", "game.ttf")));
    }

    [Fact]
    public void GivenAFontThatCannotBeRead_WhenItIsCooked_ThenTheCookFails()
    {
        var fontFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(fontFolder, "game.font.json"), Characters);
        File.WriteAllText(Path.Combine(fontFolder, "game.ttf"), "Not a font.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void WhenAnImageIsCooked_ThenItIsItsSizeAndItsPixels()
    {
        var imageFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "images")).FullName;
        var header = PngWriter.CreateHeader(1, 2, 8, 2);
        File.WriteAllBytes(Path.Combine(imageFolder, "dot.png"), PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3, 0, 4, 5, 6))));
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "images");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["dot.texture"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        Assert.Equal([1, 0, 0, 0, 2, 0, 0, 0, 1, 2, 3, 255, 4, 5, 6, 255], File.ReadAllBytes(Path.Combine(cookedFolder, "dot.texture")));
    }

    [Fact]
    public void WhenASoundIsCooked_ThenItIsItsChannelsItsLengthAndItsSamples()
    {
        var soundFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "sounds")).FullName;
        var wav = WavWriter.Write(("fmt ", WavWriter.CreateFormat(2)), ("data", [1, 2, 3, 4, 5, 6, 7, 8]));
        File.WriteAllBytes(Path.Combine(soundFolder, "shot.wav"), wav);
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "sounds");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["shot.sound"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        Assert.Equal([2, 0, 0, 0, 2, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8], File.ReadAllBytes(Path.Combine(cookedFolder, "shot.sound")));
    }

    [Fact]
    public void WhenASoundRecipeIsCooked_ThenItIsASound()
    {
        var soundFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "sounds")).FullName;
        const string Recipe = "{ \"layers\": [{ \"wave\": \"sine\", \"startHertz\": 440, \"seconds\": 0.01, \"volume\": 0.5 }] }";
        File.WriteAllText(Path.Combine(soundFolder, "shot.sound.json"), Recipe);
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "sounds");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["shot.sound"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        var cooked = File.ReadAllBytes(Path.Combine(cookedFolder, "shot.sound"));
        Assert.Equal([1, 0, 0, 0, 224, 1, 0, 0], cooked[..SoundCooker.HeaderSize]);
        Assert.Equal(SoundCooker.HeaderSize + (480 * sizeof(short)), cooked.Length);
    }

    [Fact]
    public void WhenAMusicRecipeIsCooked_ThenItIsMusic()
    {
        var musicFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "music")).FullName;
        const string Track = "{ \"layers\": [{ \"wave\": \"sine\", \"startHertz\": 262, \"seconds\": 0.01, \"volume\": 0.5 }], \"notes\": [[0, \"A4\"]] }";
        File.WriteAllText(Path.Combine(musicFolder, "cave.music.json"), $"{{ \"beatsPerMinute\": 300, \"beats\": 1, \"tracks\": [{Track}] }}");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "music");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["cave.music"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        var cooked = File.ReadAllBytes(Path.Combine(cookedFolder, "cave.music"));
        Assert.Equal([1, 0, 0, 0, 128, 37, 0, 0], cooked[..SoundCooker.HeaderSize]);
        Assert.Equal(SoundCooker.HeaderSize + (9600 * sizeof(short)), cooked.Length);
    }

    [Fact]
    public void GivenASoundThatCannotBeRead_WhenItIsCooked_ThenTheCookFails()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "shot.wav"), "Not a sound.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void WhenAModelIsCooked_ThenItHasItsSizeItsBoundsItsVerticesAndItsIndexes()
    {
        var modelsFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "models")).FullName;
        File.WriteAllBytes(Path.Combine(modelsFolder, "leaf.glb"), GlbWriter.Write(GlbWriter.Triangle, GlbWriter.TriangleData));
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked", "models");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["leaf.model3d"], Directory.EnumerateFiles(cookedFolder).Select(Path.GetFileName));
        var cooked = File.ReadAllBytes(Path.Combine(cookedFolder, "leaf.model3d"));
        Assert.Equal([ModelCooker.CookedVersion, 3, 3], MemoryMarshal.Cast<byte, int>(cooked.AsSpan(0, 12)).ToArray());
        Assert.Equal([-7, 2, -10, -1, 8, -3], MemoryMarshal.Cast<byte, float>(cooked.AsSpan(12, 24)).ToArray());
        var vertices = MemoryMarshal.Cast<byte, float>(cooked.AsSpan(ModelCooker.HeaderSize, 3 * ModelCooker.VertexSize));
        Assert.Equal([-4, 5, -6, 0, 1, 0, 0.5f, 0.25f, 1], vertices.Slice(9, 9).ToArray());
        Assert.Equal([0, 1, 2], MemoryMarshal.Cast<byte, ushort>(cooked.AsSpan(ModelCooker.HeaderSize + (3 * ModelCooker.VertexSize))).ToArray());
    }

    [Fact]
    public void GivenAModelThatCannotBeRead_WhenItIsCooked_ThenTheCookFails()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "leaf.glb"), "Not a model.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
    }

    [Fact]
    public void GivenAnImageThatCannotBeRead_WhenItIsCooked_ThenTheCookFailsAndItsCookedFileIsKept()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        var cookedFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "cooked")).FullName;
        var cookedPath = Path.Combine(cookedFolder, "dot.texture");
        File.WriteAllText(cookedPath, "From before.");
        File.SetLastWriteTimeUtc(cookedPath, DateTime.UtcNow.AddMinutes(-1));
        File.WriteAllText(Path.Combine(rawFolder, "dot.png"), "Not an image.");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        Assert.Equal("From before.", File.ReadAllText(cookedPath));
    }

    [Fact]
    public void GivenTwoFilesThatCookIntoTheSameName_WhenTheyAreCooked_ThenTheCookFailsAndNamesBoth()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        var header = PngWriter.CreateHeader(1, 1, 8, 2);
        File.WriteAllBytes(Path.Combine(rawFolder, "grass.png"), PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3))));
        File.WriteAllText(Path.Combine(rawFolder, "grass.texture"), "Another.");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        var problem = File.ReadAllLines(Path.Combine(cookedFolder, CookedAssetList.GetFileName(GpuApi.None))).Single(line => line.StartsWith("grass.texture\t", StringComparison.Ordinal));
        Assert.Contains("'grass.texture' and 'grass.png' both cook into", problem, StringComparison.Ordinal);
        Assert.Equal([1, 0, 0, 0, 1, 0, 0, 0, 1, 2, 3, 255], File.ReadAllBytes(Path.Combine(cookedFolder, "grass.texture")));
    }

    [Fact]
    public void GivenAFileWhoseNameWasTaken_WhenTheOneThatTookItIsGone_ThenItIsCooked()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        var takingPath = Path.Combine(rawFolder, "grass.png");
        var header = PngWriter.CreateHeader(1, 1, 8, 2);
        File.WriteAllText(Path.Combine(rawFolder, "grass.texture"), "Another.");
        File.WriteAllBytes(takingPath, PngWriter.Write(header, ("IDAT", PngWriter.Compress(0, 1, 2, 3))));
        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));
        File.Delete(takingPath);

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal("Another.", File.ReadAllText(Path.Combine(_folder.FullName, "Game", "assets", "cooked", "grass.texture")));
    }

    [Fact]
    public void GivenAGamesIconsWithTheNameOfDnasOwn_WhenTheyAreCooked_ThenTheCookFails()
    {
        var iconFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "dna", "own.icons")).FullName;
        File.WriteAllText(Path.Combine(iconFolder, "dot.svg"), Dot);
        var dnaIconFolder = _folder.CreateSubdirectory(Path.Combine("Dna", "Own.icons")).FullName;
        File.WriteAllText(Path.Combine(dnaIconFolder, "dot.svg"), Dot);

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions(Path.Combine(_folder.FullName, "Dna"))));
    }

    [Fact]
    public void GivenAFileThatIsStillBeingWritten_WhenTheGameIsCooked_ThenItIsNotCooked()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "hills.map2d.json.writing"), "{");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "assets", "cooked", "hills.map2d.json.writing")));
    }

    [Fact]
    public void GivenShadersCookedForAnotherApi_WhenTheGameIsCooked_ThenOnlyThoseWithoutARawFileAreRemoved()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "shaders")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "cube.slang"), "1");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");
        var metalFolder = Directory.CreateDirectory(Path.Combine(cookedFolder, "shaders", "metal")).FullName;
        File.WriteAllText(Path.Combine(metalFolder, "cube.shader"), "Metal");
        File.WriteAllText(Path.Combine(metalFolder, "gone.shader"), "Metal");
        File.WriteAllText(Path.Combine(cookedFolder, CookedAssetList.GetFileName(GpuApi.Metal)), "Metal's list");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.Equal(["cube.shader"], Directory.EnumerateFiles(metalFolder).Select(Path.GetFileName));
        Assert.Equal("Metal", File.ReadAllText(Path.Combine(metalFolder, "cube.shader")));
        Assert.True(File.Exists(Path.Combine(cookedFolder, "shaders", "none", "cube.shader")));
        Assert.True(File.Exists(Path.Combine(cookedFolder, CookedAssetList.GetFileName(GpuApi.Metal))));
    }

    [Fact]
    public void WhenOneOfDnasOwnFilesWithCapitalsIsCooked_ThenOnlyTheLettersAToZAreLowerCase()
    {
        _ = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw"));
        var dnaFolder = _folder.CreateSubdirectory("Dna").FullName;
        File.WriteAllText(Path.Combine(dnaFolder, "AZ_É.TXT"), "Hello");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions(dnaFolder)));

        var list = File.ReadAllText(Path.Combine(_folder.FullName, "Game", "assets", "cooked", "dna", CookedAssetList.GetFileName(GpuApi.None)));
        Assert.StartsWith("AZ_É.TXT\taz_É.txt\t", list, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("texts", "Hello.txt")]
    [InlineData("Texts", "hello.txt")]
    [InlineData("Ui.icons", "dot.svg")]
    [InlineData("maps", "Cave.tiles.json")]
    public void GivenARawFileWithACapitalInItsPath_WhenTheGameIsCooked_ThenItFailsAndOnlyTheOtherFilesAreCooked(string folder, string name)
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "other.txt"), "1");
        File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(rawFolder, folder)).FullName, name), Dot);
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");

        Assert.Equal(CommandLine.Failure, Cooker.Cook(CreateOptions()));

        var problem = File.ReadAllLines(Path.Combine(cookedFolder, CookedAssetList.GetFileName(GpuApi.None))).Single(line => line.StartsWith($"{folder}/{name}\t", StringComparison.Ordinal));
        Assert.Contains($"has a capital letter in its path. Rename it to '{Cooker.ToLowerCase(Path.Combine(folder, name))}'", problem, StringComparison.Ordinal);
        Assert.Equal(["other.txt"], Directory.EnumerateFiles(cookedFolder, "*.*", SearchOption.AllDirectories).Select(Path.GetFileName).Where(static x => x![0] != '.'));
    }

    [Fact]
    public void GivenAFileThatFinderMade_WhenTheGameIsCooked_ThenItIsNotCooked()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, ".DS_Store"), "Finder's");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        Assert.False(File.Exists(Path.Combine(_folder.FullName, "Game", "assets", "cooked", ".ds_store")));
    }

    [Fact]
    public void GivenFilesCookedBeforeNamesWereLowerCase_WhenTheyAreCooked_ThenOnlyTheirNewNamesAreLeft()
    {
        var rawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "texts")).FullName;
        File.WriteAllText(Path.Combine(rawFolder, "hello.txt"), "Hello");
        var lowerCaseRawFolder = _folder.CreateSubdirectory(Path.Combine("Game", "assets", "raw", "words")).FullName;
        File.WriteAllText(Path.Combine(lowerCaseRawFolder, "world.txt"), "World");
        var cookedFolder = Path.Combine(_folder.FullName, "Game", "assets", "cooked");
        var oldFolder = Directory.CreateDirectory(Path.Combine(cookedFolder, "Texts")).FullName;
        File.WriteAllText(Path.Combine(oldFolder, "Hello.txt"), "Hello");
        var lowerCaseFolder = Directory.CreateDirectory(Path.Combine(cookedFolder, "words")).FullName;
        File.WriteAllText(Path.Combine(lowerCaseFolder, "world.txt"), "World");
        File.WriteAllText(Path.Combine(cookedFolder, "Old.txt"), "Old");

        Assert.Equal(CommandLine.Success, Cooker.Cook(CreateOptions()));

        var names = Directory.EnumerateFileSystemEntries(cookedFolder, "*", SearchOption.AllDirectories).Select(Path.GetFileName);
        Assert.Equal([CookingLock.FileName, CookedAssetList.GetFileName(GpuApi.None), "hello.txt", "texts", "words", "world.txt"], names.Order(StringComparer.Ordinal));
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
