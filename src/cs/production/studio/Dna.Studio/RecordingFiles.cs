// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class RecordingFiles
{
    public static int MaximumAddedBytes => Folder.Length + 1;

    public static ReadOnlySpan<byte> Extension => ".recording"u8;

    public static ReadOnlySpan<byte> TextExtension => ".txt"u8;

    private static ReadOnlySpan<byte> Folder => "/recordings"u8;

    public static void AppendFolder(StringBounded path, ReadOnlySpan<byte> project)
    {
        _ = path.Append(GameListFunctions.GetFolder(project));
        _ = path.Append(Folder);
    }

    public static void AppendPath(
        StringBounded path,
        ReadOnlySpan<byte> project,
        ReadOnlySpan<byte> name)
    {
        AppendFolder(path, project);
        _ = path.Append("/"u8);
        _ = path.Append(name);
    }

    public static ReadOnlySpan<byte> GetName(ReadOnlySpan<byte> path)
    {
        return path[(path.LastIndexOf((byte)'/') + 1)..];
    }

    public static bool IsRecording(ReadOnlySpan<byte> name)
    {
        return (name.EndsWith(Extension) || name.EndsWith(TextExtension)) && name.IndexOfAnyInRange((byte)0, (byte)31) < 0;
    }
}
