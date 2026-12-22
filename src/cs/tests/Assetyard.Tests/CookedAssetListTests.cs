// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class CookedAssetListTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    private string RawFolder => Path.Combine(_folder.FullName, "Assets", "Raw");

    private string CookedFolder => Path.Combine(_folder.FullName, "Assets", "Cooked", "None");

    private string ListPath => Path.Combine(CookedFolder, CookedAssetList.FileName);

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void EachAssetHasItsPathsItsSizesAndWhenItWasCooked()
    {
        WriteRaw("Text/B.txt", "12345");
        WriteRaw("A.slang", "123");

        Assert.Equal(CommandLine.Success, Cook());

        var shaderTime = GetCookedTime("A.shader");
        var textTime = GetCookedTime("Text/B.txt");
        Assert.Equal([$"A.slang\tA.shader\t3\t0\t{shaderTime}", $"Text/B.txt\tText/B.txt\t5\t5\t{textTime}"], File.ReadAllLines(ListPath));
    }

    [Fact]
    public void AnAssetThatFailsHasItsProblemUntilItsFixed()
    {
        WriteRaw("Images/Dot.png", "Not an image.");
        Assert.Equal(CommandLine.Failure, Cook());

        var fields = Assert.Single(File.ReadAllLines(ListPath)).Split('\t');
        Assert.Equal(["Images/Dot.png", "Images/Dot.texture", "13", "0", string.Empty], fields[..5]);
        Assert.StartsWith($"The image 'Images{Path.DirectorySeparatorChar}Dot.png' ", Assert.Single(fields[5..]), StringComparison.Ordinal);

        File.Delete(Path.Combine(RawFolder, "Images", "Dot.png"));
        WriteRaw("Images/Dot.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        Assert.Equal(5, Assert.Single(File.ReadAllLines(ListPath)).Split('\t').Length);
    }

    [Fact]
    public void AFontsSizeIsOfBothItsFilesAndOneWithoutSettingsFails()
    {
        WriteRaw("Game.font.json", "{}");
        WriteRaw("Game.ttf", "123");
        WriteRaw("Other.ttf", "1234");

        Assert.Equal(CommandLine.Failure, Cook());

        var lines = File.ReadAllLines(ListPath).Select(line => line.Split('\t')).ToArray();
        Assert.Equal(["Game.font.json", "Other.ttf"], lines.Select(fields => fields[0]));
        Assert.Equal(["5", "4"], lines.Select(fields => fields[2]));
        Assert.All(lines, fields => Assert.True(fields.Length > 5));
    }

    [Fact]
    public void AListThatDidntChangeIsntWrittenAgain()
    {
        WriteRaw("A.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(ListPath, longAgo);

        Assert.Equal(CommandLine.Success, Cook());

        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(ListPath));
    }

    [Fact]
    public void ACookThatLeavesTheListTheSameStillWritesItSoTheGameReloads()
    {
        WriteRaw("A.txt", "1");
        Assert.Equal(CommandLine.Success, Cook());
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(Path.Combine(CookedFolder, "A.txt"), longAgo);
        File.SetLastWriteTimeUtc(ListPath, longAgo);
        WriteRaw("A.txt", "2");

        Assert.Equal(CommandLine.Success, Cook());

        Assert.NotEqual(longAgo, File.GetLastWriteTimeUtc(ListPath));
    }

    [Fact]
    public void CookingOneOfDnasOwnAssetsWritesTheListSoTheGameReloads()
    {
        var dnaFolder = Path.Combine(_folder.FullName, "Dna");
        _ = Directory.CreateDirectory(dnaFolder);
        File.WriteAllText(Path.Combine(dnaFolder, "Own.txt"), "1");
        WriteRaw("A.txt", "1");
        Assert.Equal(CommandLine.Success, Cook(dnaFolder));
        var list = File.ReadAllText(ListPath);
        var longAgo = DateTime.UtcNow.AddDays(-1);
        File.SetLastWriteTimeUtc(ListPath, longAgo);
        File.Delete(Path.Combine(CookedFolder, "Dna", "Own.txt"));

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
