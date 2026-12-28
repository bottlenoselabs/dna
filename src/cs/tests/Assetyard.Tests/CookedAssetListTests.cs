// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class CookedAssetListTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    private string RawFolder => Path.Combine(_folder.FullName, "assets", "raw");

    private string CookedFolder => Path.Combine(_folder.FullName, "assets", "cooked");

    private string ListPath => Path.Combine(CookedFolder, CookedAssetList.GetFileName(GpuApi.None));

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAssetsAreCooked_ThenTheListHasTheirPathsTheirSizesAndWhenTheyWereCooked()
    {
        WriteRaw("text/b.txt", "12345");
        WriteRaw("a.slang", "123");

        Assert.Equal(CommandLine.Success, Cook());

        var shaderTime = GetCookedTime("none/a.shader");
        var textTime = GetCookedTime("text/b.txt");
        var lines = File.ReadAllLines(ListPath).Select(line => line.Split('\t')).ToArray();
        Assert.Equal(["a.slang", "none/a.shader", "3", "0", shaderTime], lines[0][..5]);
        Assert.Equal(["text/b.txt", "text/b.txt", "5", "5", textTime], lines[1][..5]);
        Assert.All(lines, fields => Assert.Equal(64, Assert.Single(fields[5..]).Length));
    }

    [Fact]
    public void WhenAnAssetFailsAndIsThenFixed_ThenTheListHasItsProblemOnlyUntilThen()
    {
        WriteRaw("images/dot.png", "Not an image.");
        Assert.Equal(CommandLine.Failure, Cook());

        var fields = Assert.Single(File.ReadAllLines(ListPath)).Split('\t');
        Assert.Equal(["images/dot.png", "images/dot.texture", "13", "0", string.Empty, string.Empty], fields[..6]);
        Assert.StartsWith($"The image 'images{Path.DirectorySeparatorChar}dot.png' ", Assert.Single(fields[6..]), StringComparison.Ordinal);

        File.Delete(Path.Combine(RawFolder, "images", "dot.png"));
        WriteRaw("images/dot.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        Assert.Equal(6, Assert.Single(File.ReadAllLines(ListPath)).Split('\t').Length);
    }

    [Fact]
    public void GivenAFontWithSettingsAndOneWithout_WhenTheyFail_ThenTheListHasTheSizeOfAllTheirFiles()
    {
        WriteRaw("game.font.json", "{}");
        WriteRaw("game.ttf", "123");
        WriteRaw("other.ttf", "1234");

        Assert.Equal(CommandLine.Failure, Cook());

        var lines = File.ReadAllLines(ListPath).Select(line => line.Split('\t')).ToArray();
        Assert.Equal(["game.font.json", "other.ttf"], lines.Select(fields => fields[0]));
        Assert.Equal(["5", "4"], lines.Select(fields => fields[2]));
        Assert.All(lines, fields => Assert.True(fields.Length > 6));
    }

    [Fact]
    public void GivenACookedGame_WhenItIsCookedWithoutAChange_ThenTheListIsNotWrittenAgain()
    {
        WriteRaw("a.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(ListPath, longAgo);

        Assert.Equal(CommandLine.Success, Cook());

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(ListPath));
    }

    [Fact]
    public void GivenACookedGame_WhenAnAssetOfTheSameSizeIsCooked_ThenTheListIsWrittenSoTheGameReloads()
    {
        WriteRaw("a.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(Path.Combine(CookedFolder, "a.txt"), longAgo);
        File.SetLastWriteTimeUtc(ListPath, longAgo);
        WriteRaw("a.txt", "2");

        Assert.Equal(CommandLine.Success, Cook());

        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(ListPath));
    }

    [Fact]
    public void GivenACookedGame_WhenOneOfDnasOwnAssetsIsCooked_ThenTheListIsWrittenSoTheGameReloads()
    {
        var dnaFolder = Path.Combine(_folder.FullName, "Dna");
        _ = Directory.CreateDirectory(dnaFolder);
        File.WriteAllText(Path.Combine(dnaFolder, "own.txt"), "1");
        WriteRaw("a.txt", "1");
        Assert.Equal(CommandLine.Success, Cook(dnaFolder));
        var list = File.ReadAllText(ListPath);
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(ListPath, longAgo);
        File.Delete(Path.Combine(CookedFolder, "dna", "own.txt"));

        Assert.Equal(CommandLine.Success, Cook(dnaFolder));

        Assert.Equal(list, File.ReadAllText(ListPath));
        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(ListPath));
    }

    private string GetCookedTime(string path)
    {
        return File.GetLastWriteTime(Path.Combine(CookedFolder, path)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private void WriteRaw(string path, string text)
    {
        var rawPath = Path.Combine(RawFolder, path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(rawPath)!);
        File.WriteAllText(rawPath, text);
    }

    private int Cook(string? dnaAssetsFolder = null)
    {
        var options = new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc",
            DnaAssetsFolder = dnaAssetsFolder
        };
        return Cooker.Cook(options);
    }
}
