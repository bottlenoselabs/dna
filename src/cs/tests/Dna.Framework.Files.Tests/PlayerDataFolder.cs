// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class PlayerDataFolder
{
    private const string LongPathPrefix = @"\\?\";

    public static string FolderPath => GetPath("a")[..^2];

    public static string GetPath(string path)
    {
        var destination = new byte[Files.MaximumPathLength];
        var length = Files.WritePlayerDataPath(Encoding.UTF8.GetBytes(path), destination, out _);
        var systemPath = Encoding.UTF8.GetString(destination, 0, length);
        return systemPath.StartsWith(LongPathPrefix, StringComparison.Ordinal) ? systemPath[LongPathPrefix.Length..] : systemPath;
    }

    public static void Delete()
    {
        if (Directory.Exists(FolderPath))
        {
            Directory.Delete(FolderPath, true);
        }
    }
}
