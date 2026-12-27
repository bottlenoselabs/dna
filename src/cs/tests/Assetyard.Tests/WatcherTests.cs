// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class WatcherTests : IDisposable
{
    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAGameIsWatchedUntilTheInputEnds_ThenItIsCookedAndWatchingStops()
    {
        var options = CreateGame();

        Assert.Equal(CommandLine.Success, Watcher.Watch(options, Stream.Null));

        Assert.Equal("1", File.ReadAllText(Path.Combine(_folder.FullName, "Assets", "Cooked", "None", "a.txt")));
    }

    [Fact]
    public void GivenAWatchCommandAskedToStopWithItsInput_WhenItsInputEnds_ThenItStops()
    {
        var options = CreateGame();
        var assetyard = CopyAssetyardWithoutDnasAssets();
        var startInfo = new ProcessStartInfo("dotnet", [assetyard, "watch", options.Folder, "--gpu-api", "None", "--until-input-ends"])
        {
            RedirectStandardInput = true
        };
        using var process = Process.Start(startInfo)!;

        process.StandardInput.Close();

        var isEnded = process.WaitForExit(MostTime);
        if (!isEnded)
        {
            process.Kill();
            process.WaitForExit();
        }

        Assert.True(isEnded);
        Assert.Equal(CommandLine.Success, process.ExitCode);
    }

    [Fact]
    public void GivenACookedGame_WhenItsCookingLockIsTaken_ThenNothingElseCanOpenItUntilItIsReleased()
    {
        var options = CreateGame();
        Assert.Equal(CommandLine.Success, Cooker.Cook(options));
        var path = Path.Combine(_folder.FullName, "Assets", "Cooked", CookingLock.FileName);
        Assert.True(File.Exists(path));

        using (CookingLock.Take(Path.GetDirectoryName(path)!))
        {
            _ = Assert.Throws<IOException>(() => new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None));
        }

        Assert.Equal(CommandLine.Success, Cooker.Cook(options));
    }

    private string CopyAssetyardWithoutDnasAssets()
    {
        var folder = _folder.CreateSubdirectory("Assetyard").FullName;
        foreach (var name in new[] { "Assetyard.dll", "Assetyard.runtimeconfig.json" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(folder, name));
        }

        return Path.Combine(folder, "Assetyard.dll");
    }

    private CookOptions CreateGame()
    {
        var rawFolder = Path.Combine(_folder.FullName, "Assets", "Raw");
        _ = Directory.CreateDirectory(rawFolder);
        File.WriteAllText(Path.Combine(rawFolder, "A.txt"), "1");
        return new CookOptions
        {
            Folder = _folder.FullName,
            GpuApi = GpuApi.None,
            SlangCompiler = "slangc",
            DnaAssetsFolder = null
        };
    }
}
