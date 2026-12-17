// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class Cooker
{
    private static readonly string[] SkippedFolders = ["bin", "obj", "artifacts", ".git", "Cooked"];

    public static int Cook(CookOptions options)
    {
        if (!Directory.Exists(options.Folder))
        {
            Console.Error.WriteLine($"assetyard: The folder '{options.Folder}' isn't there.");
            return CommandLine.Failure;
        }

        var rawFolders = new List<string>();
        FindRawFolders(options.Folder, rawFolders);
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
        var isCooked = true;
        var cookedCount = 0;
        foreach (var rawPath in Directory.EnumerateFiles(rawFolder, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(rawFolder, rawPath);
            var isShader = ShaderCooker.IsShader(rawPath);
            var cookedPath = Path.Combine(cookedFolder, isShader ? Path.ChangeExtension(relativePath, ShaderCooker.CookedExtension) : relativePath);
            _ = cookedPaths.Add(cookedPath);
            if (IsUpToDate(rawPath, cookedPath, isShader))
            {
                continue;
            }

            _ = Directory.CreateDirectory(Path.GetDirectoryName(cookedPath)!);
            if (isShader)
            {
                isCooked &= ShaderCooker.Cook(rawPath, cookedPath, options);
            }
            else
            {
                File.Copy(rawPath, cookedPath, true);
            }

            cookedCount++;
        }

        RemoveStaleFiles(cookedFolder, cookedPaths);
        if (cookedCount > 0)
        {
            Console.WriteLine($"assetyard: Cooked {cookedCount} {(cookedCount == 1 ? "asset" : "assets")} in {rawFolder} for {options.GpuApi}.");
        }

        return isCooked;
    }

    private static bool IsUpToDate(
        string rawPath,
        string cookedPath,
        bool isShader)
    {
        if (!File.Exists(cookedPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        if (cookedTime < File.GetLastWriteTimeUtc(rawPath))
        {
            return false;
        }

        return !isShader || cookedTime >= File.GetLastWriteTimeUtc(ShaderCooker.IncludePath);
    }

    private static void RemoveStaleFiles(string cookedFolder, HashSet<string> cookedPaths)
    {
        if (!Directory.Exists(cookedFolder))
        {
            return;
        }

        foreach (var cookedPath in Directory.EnumerateFiles(cookedFolder, "*", SearchOption.AllDirectories))
        {
            if (!cookedPaths.Contains(cookedPath))
            {
                File.Delete(cookedPath);
            }
        }
    }
}
