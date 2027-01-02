// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;
using bottlenoselabs.Tools;

namespace bottlenoselabs.Assetyard;

internal static class CookedAssetList
{
    private const int CookedPathField = 1;
    private const int HashField = 5;

    public static string GetFileName(GpuApi gpuApi)
    {
        return $".{ShaderCooker.GetFolderName(gpuApi)}.assets";
    }

    public static bool IsList(string fileName)
    {
        return Enum.GetValues<GpuApi>().Any(gpuApi => fileName == GetFileName(gpuApi));
    }

    public static Dictionary<string, string> ReadHashes(string cookedFolder, GpuApi gpuApi)
    {
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        var path = Path.Combine(cookedFolder, GetFileName(gpuApi));
        if (!File.Exists(path))
        {
            return hashes;
        }

        var text = File.ReadAllText(path);
        foreach (var line in text.Split('\n'))
        {
            var fields = line.Split('\t');
            if (fields.Length > HashField)
            {
                hashes[fields[CookedPathField]] = fields[HashField];
            }
        }

        return hashes;
    }

    public static void Write(
        string cookedFolder,
        GpuApi gpuApi,
        IEnumerable<CookedAsset> assets,
        bool isAnyCooked)
    {
        var text = new StringBuilder();
        foreach (var asset in assets.OrderBy(asset => asset.RawPath, StringComparer.Ordinal))
        {
            var time = asset.CookedTime?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
            string[] fields =
            [
                asset.RawPath,
                asset.CookedPath,
                asset.RawSize.ToString(CultureInfo.InvariantCulture),
                asset.CookedSize.ToString(CultureInfo.InvariantCulture),
                time,
                asset.Hash,
                .. asset.Problems
            ];
            _ = text.AppendJoin('\t', fields.Select(field => field.Replace('\t', ' '))).Append('\n');
        }

        var path = Path.Combine(cookedFolder, GetFileName(gpuApi));
        var list = text.ToString();
        if (!isAnyCooked && File.Exists(path) && File.ReadAllText(path) == list)
        {
            return;
        }

        _ = Directory.CreateDirectory(cookedFolder);
        FileReplacer.Write(path, list);
    }
}
