// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Tools;

namespace bottlenoselabs.Assetyard;

internal static class Cooker
{
    internal const string CookedDnaFolderName = "dna";

    private const string DnaFolderName = "Dna";
    private const string FinderFileName = ".DS_Store";
    private const string OriginExtension = ".origin.json";

    private static readonly string[] SkippedFolders = ["bin", "obj", "artifacts", ".git", "cooked"];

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
        var rawFolder = Path.Combine(folder, "assets", "raw");
        if (Directory.Exists(rawFolder))
        {
            rawFolders.Add(rawFolder);
        }

        foreach (var subfolder in Directory.EnumerateDirectories(folder))
        {
            var name = Path.GetFileName(subfolder);
            if (!SkippedFolders.Contains(name, StringComparer.OrdinalIgnoreCase) && !name.Equals("assets", StringComparison.OrdinalIgnoreCase))
            {
                FindRawFolders(subfolder, rawFolders);
            }
        }
    }

    internal static bool CookAndReplace(string cookedPath, Func<string, bool> cook)
    {
        var writingPath = cookedPath + FileReplacer.WritingExtension;
        if (!cook(writingPath))
        {
            return false;
        }

        File.Move(writingPath, cookedPath, true);
        return true;
    }

    internal static string CookIfChanged(
        Func<IEnumerable<string>> getRawPaths,
        string cookedPath,
        string? hashBefore,
        Func<string, bool> cook,
        ref int cookedCount)
    {
        try
        {
            var rawHash = CookedAssetHash.CreateOfRaw(getRawPaths());
            if (File.Exists(cookedPath) && CookedAssetHash.Create(rawHash, cookedPath) == hashBefore)
            {
                return hashBefore;
            }

            _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
            if (!CookAndReplace(cookedPath, cook))
            {
                return string.Empty;
            }

            cookedCount++;
            return CookedAssetHash.Create(rawHash, cookedPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            CookProblems.Write($"assetyard: '{cookedPath}' couldn't be cooked: {exception.Message}");
            return string.Empty;
        }
    }

    private static bool CookFolder(string rawFolder, CookOptions options)
    {
        var assetsFolder = Path.GetDirectoryName(rawFolder)!;
        var cookedFolder = Path.Combine(assetsFolder, "cooked");
        using var cookingLock = CookingLock.Take(cookedFolder);
        RemoveOldNames(cookedFolder);
        var cookedPaths = new Dictionary<string, string>(StringComparer.Ordinal);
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
            var cookedDnaFolder = Path.Combine(cookedFolder, CookedDnaFolderName);
            var dnaAssets = new List<CookedAsset>();
            isCooked &= CookFiles(
                options.DnaAssetsFolder,
                cookedDnaFolder,
                options,
                cookedPaths,
                dnaAssets,
                out var dnaCookedCount);
            CookedAssetList.Write(
                cookedDnaFolder,
                options.GpuApi,
                dnaAssets,
                dnaCookedCount > 0);
            cookedCount += dnaCookedCount;
        }

        RemoveStaleFiles(cookedFolder, options.GpuApi, cookedPaths);
        CookedAssetList.Write(
            cookedFolder,
            options.GpuApi,
            assets,
            cookedCount > 0);
        if (cookedCount > 0)
        {
            Console.WriteLine($"assetyard: Cooked {cookedCount} {(cookedCount == 1 ? "asset" : "assets")} in {rawFolder} for {options.GpuApi}.");
        }

        return isCooked;
    }

    private static bool CookFiles(
        string rawFolder,
        string cookedFolder,
        CookOptions options,
        Dictionary<string, string> cookedPaths,
        List<CookedAsset> assets,
        out int cookedCount)
    {
        var isCooked = true;
        _ = CookProblems.Take(rawFolder);
        var hashes = CookedAssetList.ReadHashes(cookedFolder, options.GpuApi);
        var iconFolders = new SortedSet<string>(StringComparer.Ordinal);
        cookedCount = 0;
        var rawPaths = Directory.EnumerateFiles(rawFolder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal);
        foreach (var rawPath in rawPaths)
        {
            if (IsSkipped(rawPath))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(rawFolder, rawPath);
            if (rawFolder != options.DnaAssetsFolder && !IsLowerCase(relativePath))
            {
                CookProblems.Write($"assetyard: '{rawPath}' has a capital letter in its path. Rename it to '{ToLowerCase(relativePath)}'.");
                isCooked = false;
                AddAsset(
                    assets,
                    rawFolder,
                    [rawPath],
                    cookedFolder,
                    null,
                    string.Empty);
                continue;
            }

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
                    AddAsset(
                        assets,
                        rawFolder,
                        [rawPath],
                        cookedFolder,
                        null,
                        string.Empty);
                }

                continue;
            }

            if (AnimationClip2DCooker.IsParts(rawPath) || Map2DCooker.IsTiles(rawPath))
            {
                continue;
            }

            var kind = GetKind(rawPath);
            var cookedPath = Path.Combine(cookedFolder, ToLowerCase(GetCookedPath(relativePath, kind, options.GpuApi)));
            if (!TakeCookedPath(cookedPaths, cookedPath, rawPath))
            {
                isCooked = false;
                AddAsset(
                    assets,
                    rawFolder,
                    GetRawPaths(rawPath, kind),
                    cookedFolder,
                    null,
                    string.Empty);
                continue;
            }

            var hash = CookIfChanged(
                () => GetPathsToHash(rawPath, kind, options.GpuApi),
                cookedPath,
                hashes.GetValueOrDefault(GetAssetPath(cookedFolder, cookedPath)),
                writingPath => CookFile(
                    rawPath,
                    writingPath,
                    options,
                    kind),
                ref cookedCount);
            isCooked &= hash.Length > 0;
            AddAsset(
                assets,
                rawFolder,
                GetRawPaths(rawPath, kind),
                cookedFolder,
                cookedPath,
                hash);
        }

        foreach (var iconFolder in iconFolders)
        {
            var cookedPath = Path.Combine(cookedFolder, ToLowerCase(Path.GetRelativePath(rawFolder, iconFolder)));
            if (!TakeCookedPath(cookedPaths, cookedPath, iconFolder))
            {
                isCooked = false;
                AddAsset(
                    assets,
                    rawFolder,
                    [iconFolder, .. Directory.EnumerateFiles(iconFolder)],
                    cookedFolder,
                    null,
                    string.Empty);
                continue;
            }

            var hash = CookIfChanged(
                () => IconCooker.FindFiles(iconFolder),
                cookedPath,
                hashes.GetValueOrDefault(GetAssetPath(cookedFolder, cookedPath)),
                writingPath => IconCooker.Cook(iconFolder, writingPath),
                ref cookedCount);
            isCooked &= hash.Length > 0;
            AddAsset(
                assets,
                rawFolder,
                [iconFolder, .. Directory.EnumerateFiles(iconFolder)],
                cookedFolder,
                cookedPath,
                hash);
        }

        return isCooked;
    }

    private static bool IsSkipped(string rawPath)
    {
        return rawPath.EndsWith(FileReplacer.WritingExtension, StringComparison.Ordinal)
            || rawPath.EndsWith(OriginExtension, StringComparison.OrdinalIgnoreCase)
            || Path.GetFileName(rawPath) == FinderFileName;
    }

    private static bool TakeCookedPath(
        Dictionary<string, string> cookedPaths,
        string cookedPath,
        string rawPath)
    {
        if (cookedPaths.TryAdd(cookedPath, rawPath))
        {
            return true;
        }

        CookProblems.Write($"assetyard: '{rawPath}' and '{cookedPaths[cookedPath]}' both cook into '{cookedPath}'. Rename one of them.");
        return false;
    }

    internal static bool IsLowerCase(string path)
    {
        return !path.Any(char.IsAsciiLetterUpper);
    }

    internal static string ToLowerCase(string path)
    {
        return string.Concat(path.Select(character => char.IsAsciiLetterUpper(character) ? char.ToLowerInvariant(character) : character));
    }

    private static void AddAsset(
        List<CookedAsset> assets,
        string rawFolder,
        string[] rawPaths,
        string cookedFolder,
        string? cookedPath,
        string hash)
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
            Hash = hash,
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

    internal static string[] GetPathsToHash(
        string rawPath,
        RawAssetKind kind,
        GpuApi gpuApi)
    {
        return kind switch
        {
            RawAssetKind.Shader => [rawPath, ShaderCooker.GetIncludePath(gpuApi)],
            RawAssetKind.AnimationClip2D => AnimationClip2DCooker.GetRawPaths(rawPath),
            RawAssetKind.Map2D => Map2DCooker.GetRawPaths(rawPath),
            _ => GetRawPaths(rawPath, kind)
        };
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

        if (SoundCooker.IsSound(rawPath))
        {
            return RawAssetKind.Sound;
        }

        if (ModelCooker.IsModel(rawPath))
        {
            return RawAssetKind.Model;
        }

        return ImageCooker.IsImage(rawPath) ? RawAssetKind.Image : RawAssetKind.Other;
    }

    private static string GetCookedPath(
        string relativePath,
        RawAssetKind kind,
        GpuApi gpuApi)
    {
        return kind switch
        {
            RawAssetKind.Shader => ShaderCooker.GetCookedPath(relativePath, gpuApi),
            RawAssetKind.Font => FontCooker.GetCookedPath(relativePath),
            RawAssetKind.AnimationClip2D => AnimationClip2DCooker.GetCookedPath(relativePath),
            RawAssetKind.Map2D => Map2DCooker.GetCookedPath(relativePath),
            RawAssetKind.Image => Path.ChangeExtension(relativePath, ImageCooker.CookedExtension),
            RawAssetKind.Sound => SoundCooker.GetCookedPath(relativePath),
            RawAssetKind.Model => Path.ChangeExtension(relativePath, ModelCooker.CookedExtension),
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
            case RawAssetKind.Sound:
                return SoundCooker.Cook(rawPath, cookedPath);
            case RawAssetKind.Model:
                return ModelCooker.Cook(rawPath, cookedPath);
            default:
                File.Copy(rawPath, cookedPath, true);
                return true;
        }
    }

    private static void RemoveOldNames(string cookedFolder)
    {
        if (!Directory.Exists(cookedFolder))
        {
            return;
        }

        foreach (var path in Directory.GetFiles(cookedFolder))
        {
            var name = Path.GetFileName(path);
            if (name != ToLowerCase(name))
            {
                File.Delete(path);
            }
        }

        foreach (var folder in Directory.GetDirectories(cookedFolder))
        {
            var name = Path.GetFileName(folder);
            if (name == ToLowerCase(name))
            {
                RemoveOldNames(folder);
            }
            else
            {
                Directory.Delete(folder, true);
            }
        }
    }

    private static void RemoveStaleFiles(
        string cookedFolder,
        GpuApi gpuApi,
        Dictionary<string, string> cookedPaths)
    {
        foreach (var cookedPath in Directory.EnumerateFiles(cookedFolder, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetFileName(cookedPath);
            if (name == CookingLock.FileName || CookedAssetList.IsList(name))
            {
                continue;
            }

            var pathForThisApi = ShaderCooker.IsCookedForAnotherApi(cookedPath, gpuApi) ? ShaderCooker.GetPathForApi(cookedPath, gpuApi) : cookedPath;
            if (!cookedPaths.ContainsKey(pathForThisApi))
            {
                File.Delete(cookedPath);
            }
        }
    }
}
