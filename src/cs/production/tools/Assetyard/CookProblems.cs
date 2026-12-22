// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class CookProblems
{
    private const string Prefix = "assetyard: ";

    [ThreadStatic]
    private static List<string>? _lines;

    public static void Write(string text)
    {
        Console.Error.WriteLine(text);
        _lines ??= [];
        _lines.AddRange(text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    public static string[] Take(string rawFolder)
    {
        var folder = rawFolder + Path.DirectorySeparatorChar;
        var lines = _lines?.Select(line => Shorten(line, folder)).ToArray() ?? [];
        _lines?.Clear();
        return lines;
    }

    private static string Shorten(string line, string folder)
    {
        var message = line.StartsWith(Prefix, StringComparison.Ordinal) ? line[Prefix.Length..] : line;
        return message.Replace(folder, string.Empty, StringComparison.Ordinal);
    }
}
