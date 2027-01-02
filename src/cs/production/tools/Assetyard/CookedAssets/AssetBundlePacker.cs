// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Assetyard;

internal static class AssetBundlePacker
{
    public const int Version = 1;

    private const string MainBundleName = "assets.bundle";
    private const string BundlesFolderName = "assets";
    private const string BundleExtension = ".bundle";
    private const int HeaderBytes = 16;
    private const int EntryBytes = 24;

    public static int Pack(
        string folder,
        GpuApi gpuApi,
        string outputFolder,
        bool hasMusic)
    {
        var cookedFolder = Path.Combine(folder, "assets", "cooked");
        if (!File.Exists(Path.Combine(cookedFolder, CookedAssetList.GetFileName(gpuApi))))
        {
            Console.Error.WriteLine($"assetyard: There's nothing to pack for {gpuApi} in '{cookedFolder}'. Cook the game's assets first.");
            return CommandLine.Failure;
        }

        using var cookingLock = CookingLock.Take(cookedFolder);
        var assets = FindAssets(cookedFolder, gpuApi);
        if (!hasMusic)
        {
            _ = assets.RemoveAll(static asset => asset.File.Extension == SoundCooker.CookedMusicExtension);
        }

        Write(Path.Combine(outputFolder, MainBundleName), assets.Where(asset => asset.Bundle.Length == 0));
        var bundles = assets.Where(asset => asset.Bundle.Length > 0).GroupBy(asset => asset.Bundle);
        foreach (var bundle in bundles)
        {
            Write(Path.Combine(outputFolder, BundlesFolderName, bundle.Key), bundle);
        }

        return CommandLine.Success;
    }

    private static List<(string Bundle, byte[] Path, FileInfo File)> FindAssets(string cookedFolder, GpuApi gpuApi)
    {
        var assets = new List<(string Bundle, byte[] Path, FileInfo File)>();
        foreach (var filePath in Directory.EnumerateFiles(cookedFolder, "*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(cookedFolder, filePath).Replace(Path.DirectorySeparatorChar, '/');
            var isInListsFolder = Path.GetDirectoryName(path) is "" or Cooker.CookedDnaFolderName;
            var isList = isInListsFolder && CookedAssetList.IsList(Path.GetFileName(path));
            if (!isList && path != CookingLock.FileName && !ShaderCooker.IsCookedForAnotherApi(filePath, gpuApi))
            {
                assets.Add((GetBundle(path), Encoding.UTF8.GetBytes(path), new FileInfo(filePath)));
            }
        }

        assets.Sort((left, right) => left.Path.AsSpan().SequenceCompareTo(right.Path));
        return assets;
    }

    private static string GetBundle(string path)
    {
        var end = path.IndexOf(BundleExtension + "/", StringComparison.Ordinal);
        return end < 0 ? string.Empty : path[..(end + BundleExtension.Length)];
    }

    private static void Write(string bundlePath, IEnumerable<(string Bundle, byte[] Path, FileInfo File)> assetsOfBundle)
    {
        var assets = assetsOfBundle.ToList();
        _ = Directory.CreateDirectory(Path.GetDirectoryName(bundlePath)!);
        using var stream = File.Create(bundlePath);
        using var writer = new BinaryWriter(stream);
        WriteList(writer, assets);
        foreach (var (_, _, file) in assets)
        {
            using var asset = file.OpenRead();
            asset.CopyTo(stream);
        }

        Console.WriteLine($"assetyard: Packed {assets.Count} {(assets.Count == 1 ? "asset" : "assets")} into {bundlePath}.");
    }

    private static void WriteList(BinaryWriter writer, List<(string Bundle, byte[] Path, FileInfo File)> assets)
    {
        var pathsBytes = assets.Sum(asset => asset.Path.Length);
        writer.Write(Version);
        writer.Write(assets.Count);
        writer.Write(pathsBytes);
        writer.Write(0);
        var pathStart = 0;
        var assetStart = (long)HeaderBytes + (EntryBytes * assets.Count) + pathsBytes;
        foreach (var (_, path, file) in assets)
        {
            writer.Write(assetStart);
            writer.Write(file.Length);
            writer.Write(pathStart);
            writer.Write(path.Length);
            pathStart += path.Length;
            assetStart += file.Length;
        }

        foreach (var (_, path, _) in assets)
        {
            writer.Write(path);
        }
    }
}
