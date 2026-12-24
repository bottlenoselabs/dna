// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;
using bottlenoselabs.Tools;

namespace bottlenoselabs.Assetyard;

internal static class CookedAssetList
{
    public const string FileName = ".assets";

    public static void Write(
        string cookedFolder,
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
                .. asset.Problems
            ];
            _ = text.AppendJoin('\t', fields.Select(field => field.Replace('\t', ' '))).Append('\n');
        }

        var path = Path.Combine(cookedFolder, FileName);
        var list = text.ToString();
        if (!isAnyCooked && File.Exists(path) && File.ReadAllText(path) == list)
        {
            return;
        }

        _ = Directory.CreateDirectory(cookedFolder);
        FileReplacer.Write(path, list);
    }
}
