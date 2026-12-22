// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

namespace bottlenoselabs.Assetyard;

internal static class Cooker
{
    public const string ChangesFileName = ".cooked";

    private const string DnaFolderName = "Dna";

    private static readonly string[] SkippedFolders = ["bin", "obj", "artifacts", ".git", "Cooked"];

    public static string DnaAssetsFolder { get; } = Path.Combine(AppContext.BaseDirectory, DnaFolderName);

    public static int Cook(CookOptions options)
    {
        if (!Directory.Exists(options.Folder))
        {
            Console.Error.WriteLine($"assetyard: The folder '{options.Folder}' isn't there.");
            return CommandLine.Failure;
        }

        return Cook(FindRawFolders(options.Folder), options);
    }

    public static List<string> FindRawFolders(string folder)
    {
        var rawFolders = new List<string>();
        FindRawFolders(folder, rawFolders);
        return rawFolders;
    }

    public static int Cook(List<string> rawFolders, CookOptions options)
    {
        var isCooked = true;
        foreach (var rawFolder in rawFolders)
        {
            isCooked &= CookFolder(rawFolder, options);
        }

        return isCooked ? CommandLine.Success : CommandLine.Failure;
    }

    private static void FindRawFolders(string folder, List<string> rawFolders)
    {
        var rawFolder = Path.Combine(folder, "Assets", "Raw");
        if (Directory.Exists(rawFolder))
        {
            rawFolders.Add(rawFolder);
        }

        foreach (var subfolder in Directory.EnumerateDirectories(folder))
        {
            var name = Path.GetFileName(subfolder);
            if (!SkippedFolders.Contains(name, StringComparer.OrdinalIgnoreCase) && !name.Equals("Assets", StringComparison.OrdinalIgnoreCase))
            {
                FindRawFolders(subfolder, rawFolders);
            }
        }
    }

    private static bool CookFolder(string rawFolder, CookOptions options)
    {
        var assetsFolder = Path.GetDirectoryName(rawFolder)!;
        var cookedFolder = Path.Combine(assetsFolder, "Cooked", options.GpuApi.ToString());
        var cookedPaths = new HashSet<string>(StringComparer.Ordinal);
        var assets = new List<CookedAsset>();
        var isCooked = CookFiles(
            rawFolder,
            cookedFolder,
            options,
            cookedPaths,
            assets,
            out var cookedCount);
        if (Directory.Exists(options.DnaAssetsFolder))
        {
            isCooked &= CookFiles(
                options.DnaAssetsFolder,
                Path.Combine(cookedFolder, DnaFolderName),
                options,
                cookedPaths,
                [],
                out var dnaCookedCount);
            cookedCount += dnaCookedCount;
        }

        RemoveStaleFiles(cookedFolder, cookedPaths);
        CookedAssetList.Write(cookedFolder, assets);
        if (cookedCount > 0)
        {
            WriteChanges(cookedFolder);
            Console.WriteLine($"assetyard: Cooked {cookedCount} {(cookedCount == 1 ? "asset" : "assets")} in {rawFolder} for {options.GpuApi}.");
        }

        return isCooked;
    }

    private static bool CookFiles(
        string rawFolder,
        string cookedFolder,
        CookOptions options,
        HashSet<string> cookedPaths,
        List<CookedAsset> assets,
        out int cookedCount)
    {
        var isCooked = true;
        _ = CookProblems.Take(rawFolder);
        var iconFolders = new SortedSet<string>(StringComparer.Ordinal);
        cookedCount = 0;
        foreach (var rawPath in Directory.EnumerateFiles(rawFolder, "*", SearchOption.AllDirectories))
        {
            if (IconCooker.TryGetFolder(rawFolder, rawPath, out var iconFolder))
            {
                _ = iconFolders.Add(iconFolder);
                continue;
            }

            if (FontCooker.IsOutlines(rawPath))
            {
                if (!HasFontSettings(rawPath))
                {
                    isCooked = false;
                    AddAsset(assets, rawFolder, [rawPath], cookedFolder, null);
                }

                continue;
            }

            if (AnimationClip2DCooker.IsParts(rawPath) || Map2DCooker.IsTiles(rawPath))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(rawFolder, rawPath);
            var kind = GetKind(rawPath);
            var cookedPath = Path.Combine(cookedFolder, GetCookedPath(relativePath, kind));
            _ = cookedPaths.Add(cookedPath);
            if (!IsUpToDate(
                rawPath,
                cookedPath,
                options.GpuApi,
                kind))
            {
                _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
                var isFileCooked = CookFile(
                    rawPath,
                    cookedPath,
                    options,
                    kind);
                isCooked &= isFileCooked;
                cookedCount += isFileCooked ? 1 : 0;
            }

            AddAsset(assets, rawFolder, GetRawPaths(rawPath, kind), cookedFolder, cookedPath);
        }

        foreach (var iconFolder in iconFolders)
        {
            var cookedPath = Path.Combine(cookedFolder, Path.GetRelativePath(rawFolder, iconFolder));
            _ = cookedPaths.Add(cookedPath);
            if (!IconCooker.IsUpToDate(iconFolder, cookedPath))
            {
                _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
                var isFolderCooked = IconCooker.Cook(iconFolder, cookedPath);
                isCooked &= isFolderCooked;
                cookedCount += isFolderCooked ? 1 : 0;
            }

            AddAsset(assets, rawFolder, [iconFolder, .. Directory.EnumerateFiles(iconFolder)], cookedFolder, cookedPath);
        }

        return isCooked;
    }

    private static void AddAsset(
        List<CookedAsset> assets,
        string rawFolder,
        string[] rawPaths,
        string cookedFolder,
        string? cookedPath)
    {
        var cookedFile = cookedPath == null ? null : new FileInfo(cookedPath);
        var isThere = cookedFile is { Exists: true };
        var asset = new CookedAsset
        {
            RawPath = GetAssetPath(rawFolder, rawPaths[0]),
            CookedPath = cookedPath == null ? string.Empty : GetAssetPath(cookedFolder, cookedPath),
            RawSize = rawPaths.Where(File.Exists).Sum(path => new FileInfo(path).Length),
            CookedSize = isThere ? cookedFile!.Length : 0,
            CookedTime = isThere ? cookedFile!.LastWriteTime : null,
            Problems = CookProblems.Take(rawFolder)
        };
        assets.Add(asset);
    }

    private static string GetAssetPath(string folder, string path)
    {
        return Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/');
    }

    private static string[] GetRawPaths(string rawPath, RawAssetKind kind)
    {
        return kind == RawAssetKind.Font ? [rawPath, FontCooker.GetOutlinesPath(rawPath)] : [rawPath];
    }

    private static bool HasFontSettings(string outlinesPath)
    {
        var settingsPath = FontCooker.GetSettingsPath(outlinesPath);
        if (File.Exists(settingsPath))
        {
            return true;
        }

        CookProblems.Write($"assetyard: The font '{outlinesPath}' needs '{Path.GetFileName(settingsPath)}' beside it with the characters to cook, such as {{\"characters\": \"ABC\"}}.");
        return false;
    }

    private static void WriteChanges(string cookedFolder)
    {
        var changesPath = Path.Combine(cookedFolder, ChangesFileName);
        var writingPath = changesPath + ".writing";
        File.WriteAllText(writingPath, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
        File.Move(writingPath, changesPath, true);
    }

    private static RawAssetKind GetKind(string rawPath)
    {
        if (ShaderCooker.IsShader(rawPath))
        {
            return RawAssetKind.Shader;
        }

        if (FontCooker.IsSettings(rawPath))
        {
            return RawAssetKind.Font;
        }

        if (AnimationClip2DCooker.IsClip(rawPath))
        {
            return RawAssetKind.AnimationClip2D;
        }

        if (Map2DCooker.IsMap(rawPath))
        {
            return RawAssetKind.Map2D;
        }

        return ImageCooker.IsImage(rawPath) ? RawAssetKind.Image : RawAssetKind.Other;
    }

    private static string GetCookedPath(string relativePath, RawAssetKind kind)
    {
        return kind switch
        {
            RawAssetKind.Shader => Path.ChangeExtension(relativePath, ShaderCooker.CookedExtension),
            RawAssetKind.Font => FontCooker.GetCookedPath(relativePath),
            RawAssetKind.AnimationClip2D => AnimationClip2DCooker.GetCookedPath(relativePath),
            RawAssetKind.Map2D => Map2DCooker.GetCookedPath(relativePath),
            RawAssetKind.Image => Path.ChangeExtension(relativePath, ImageCooker.CookedExtension),
            _ => relativePath
        };
    }

    private static bool CookFile(
        string rawPath,
        string cookedPath,
        CookOptions options,
        RawAssetKind kind)
    {
        switch (kind)
        {
            case RawAssetKind.Shader:
                return ShaderCooker.Cook(rawPath, cookedPath, options);
            case RawAssetKind.Font:
                return FontCooker.Cook(rawPath, cookedPath);
            case RawAssetKind.AnimationClip2D:
                return AnimationClip2DCooker.Cook(rawPath, cookedPath);
            case RawAssetKind.Map2D:
                return Map2DCooker.Cook(rawPath, cookedPath);
            case RawAssetKind.Image:
                return ImageCooker.Cook(rawPath, cookedPath);
            default:
                File.Copy(rawPath, cookedPath, true);
                return true;
        }
    }

    private static bool IsUpToDate(
        string rawPath,
        string cookedPath,
        GpuApi gpuApi,
        RawAssetKind kind)
    {
        if (kind == RawAssetKind.Font)
        {
            return FontCooker.IsUpToDate(rawPath, cookedPath);
        }

        if (kind == RawAssetKind.AnimationClip2D)
        {
            return AnimationClip2DCooker.IsUpToDate(rawPath, cookedPath);
        }

        if (kind == RawAssetKind.Map2D)
        {
            return Map2DCooker.IsUpToDate(rawPath, cookedPath);
        }

        if (!File.Exists(cookedPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        if (cookedTime < File.GetLastWriteTimeUtc(rawPath))
        {
            return false;
        }

        return kind != RawAssetKind.Shader || cookedTime >= File.GetLastWriteTimeUtc(ShaderCooker.GetIncludePath(gpuApi));
    }

    private static void RemoveStaleFiles(string cookedFolder, HashSet<string> cookedPaths)
    {
        if (!Directory.Exists(cookedFolder))
        {
            return;
        }

        foreach (var cookedPath in Directory.EnumerateFiles(cookedFolder, "*", SearchOption.AllDirectories))
        {
            if (!cookedPaths.Contains(cookedPath) && Path.GetFileName(cookedPath) is not ChangesFileName and not CookedAssetList.FileName)
            {
                File.Delete(cookedPath);
            }
        }
    }
}
