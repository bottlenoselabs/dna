// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Assetyard;

internal static class AssetBundlePacker
{
    public const int Version = 1;

    private const int HeaderBytes = 16;
    private const int EntryBytes = 24;

    public static int Pack(
        string folder,
        GpuApi gpuApi,
        string bundlePath)
    {
        var allCookedFolder = Path.Combine(folder, "Assets", "Cooked");
        var cookedFolder = Path.Combine(allCookedFolder, gpuApi.ToString());
        if (!Directory.Exists(cookedFolder))
        {
            Console.Error.WriteLine($"assetyard: There's nothing to pack in '{cookedFolder}'. Cook the game's assets first.");
            return CommandLine.Failure;
        }

        using var cookingLock = CookingLock.Take(allCookedFolder);
        var assets = FindAssets(cookedFolder);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(bundlePath))!);
        using var stream = File.Create(bundlePath);
        using var writer = new BinaryWriter(stream);
        WriteList(writer, assets);
        foreach (var (_, file) in assets)
        {
            using var asset = file.OpenRead();
            asset.CopyTo(stream);
        }

        Console.WriteLine($"assetyard: Packed {assets.Count} {(assets.Count == 1 ? "asset" : "assets")} into {bundlePath}.");
        return CommandLine.Success;
    }

    private static List<(byte[] Path, FileInfo File)> FindAssets(string cookedFolder)
    {
        var assets = new List<(byte[] Path, FileInfo File)>();
        foreach (var filePath in Directory.EnumerateFiles(cookedFolder, "*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(cookedFolder, filePath).Replace(Path.DirectorySeparatorChar, '/');
            if (path != CookedAssetList.FileName)
            {
                assets.Add((Encoding.UTF8.GetBytes(path), new FileInfo(filePath)));
            }
        }

        assets.Sort((left, right) => left.Path.AsSpan().SequenceCompareTo(right.Path));
        return assets;
    }

    private static void WriteList(BinaryWriter writer, List<(byte[] Path, FileInfo File)> assets)
    {
        var pathsBytes = assets.Sum(asset => asset.Path.Length);
        writer.Write(Version);
        writer.Write(assets.Count);
        writer.Write(pathsBytes);
        writer.Write(0);
        var pathStart = 0;
        var assetStart = (long)HeaderBytes + (EntryBytes * assets.Count) + pathsBytes;
        foreach (var (path, file) in assets)
        {
            writer.Write(assetStart);
            writer.Write(file.Length);
            writer.Write(pathStart);
            writer.Write(path.Length);
            pathStart += path.Length;
            assetStart += file.Length;
        }

        foreach (var (path, _) in assets)
        {
            writer.Write(path);
        }
    }
}
