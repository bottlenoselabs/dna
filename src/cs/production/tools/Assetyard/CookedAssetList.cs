// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Assetyard;

internal static class CookedAssetList
{
    public const string FileName = ".assets";

    private const int MostTries = 10;

    private static readonly TimeSpan TimeBetweenTries = TimeSpan.FromMilliseconds(10);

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
        var writingPath = path + ".writing";
        File.WriteAllText(writingPath, list);
        Replace(writingPath, path);
    }

    private static void Replace(string writingPath, string path)
    {
        for (var i = 1; i <= MostTries; i++)
        {
            try
            {
                File.Move(writingPath, path, true);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (i == MostTries)
                {
                    Console.Error.WriteLine($"assetyard: The list of assets '{path}' couldn't be written: {exception.Message}");
                    File.Delete(writingPath);
                    return;
                }

                Thread.Sleep(TimeBetweenTries);
            }
        }
    }
}
