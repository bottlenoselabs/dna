// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class RecordingFiles
{
    public static int MaximumAddedBytes => Folder.Length + 1;

    public static ReadOnlySpan<byte> Extension => ".recording"u8;

    public static ReadOnlySpan<byte> TextExtension => ".txt"u8;

    private static StringSpan Folder => "/recordings"u8;

    public static void AppendFolder(StringBounded path, StringSpan project)
    {
        _ = path.Append(GameListFunctions.GetFolder(project));
        _ = path.Append(Folder);
    }

    public static void AppendPath(
        StringBounded path,
        StringSpan project,
        StringSpan name)
    {
        AppendFolder(path, project);
        _ = path.Append("/"u8);
        _ = path.Append(name);
    }

    public static StringSpan GetName(StringSpan path)
    {
        var utf8 = path.AsUtf8();
        return utf8[(utf8.LastIndexOf((byte)'/') + 1)..];
    }

    public static bool IsRecording(StringSpan name)
    {
        var utf8 = name.AsUtf8();
        return (utf8.EndsWith(Extension) || utf8.EndsWith(TextExtension)) && utf8.IndexOfAnyInRange((byte)0, (byte)31) < 0;
    }
}
