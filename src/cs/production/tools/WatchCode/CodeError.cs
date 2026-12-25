// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.RegularExpressions;

namespace bottlenoselabs.WatchCode;

internal sealed partial record CodeError(string Source, string Message)
{
    public static CodeError Parse(string text)
    {
        var match = ErrorPattern.Match(text);
        if (!match.Success)
        {
            return new CodeError(string.Empty, text.Trim().ReplaceLineEndings(" "));
        }

        var file = GetRelativePath(match.Groups["file"].Value, match.Groups["project"].Value);
        var line = match.Groups["line"].Value;
        return new CodeError(line.Length == 0 ? file : $"{file}:{line}", match.Groups["message"].Value);
    }

    [GeneratedRegex(@"^(?<file>.*?)(\((?<line>\d+)[\d,-]*\))? ?: error (: )?(?<message>.*?)( \[(?<project>[^\[\]]+)\])?$", RegexOptions.ExplicitCapture)]
    private static partial Regex ErrorPattern { get; }

    private static string GetRelativePath(string file, string project)
    {
        if (project.Length == 0)
        {
            return Path.GetFileName(file);
        }

        var folder = Path.GetDirectoryName(project) + Path.DirectorySeparatorChar;
        return file.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
            ? file[folder.Length..].Replace('\\', '/')
            : Path.GetFileName(file);
    }
}
