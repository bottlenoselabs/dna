// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int FoundFileBytes = 592;
    private const int FoundFileNameOffset = 44;
    private const int MaximumFoundNameLength = 260;
    private const int MaximumBytesPerCharacter = 3;

    [SupportedOSPlatform("windows")]
    private static bool ListFilesOnWindows(
        ReadOnlySpan<byte> path,
        Span<byte> names,
        out int length,
        out bool isWhole)
    {
        length = 0;
        isWhole = true;
        var pattern = "\\*\0"u8;
        Span<char> text = stackalloc char[MaximumPathLength + pattern.Length];
        var textLength = Utf16.Write(path, text, out _);
        _ = Utf16.Write(pattern, text[textLength..], out _);
        Span<uint> found = stackalloc uint[FoundFileBytes / sizeof(uint)];
        fixed (char* textStart = text)
        fixed (uint* foundStart = found)
        {
            unsafe
            {
                var search = Kernel32.FindFirstFile(textStart, foundStart);
                if (search == None)
                {
                    return false;
                }

                var isFound = true;
                while (isWhole && isFound)
                {
                    isWhole = TryAddFoundFile(found, names, ref length);
                    isFound = Kernel32.FindNextFile(search, foundStart) != 0;
                }

                _ = Kernel32.CloseSearch(search);
            }
        }

        return true;
    }

    [SupportedOSPlatform("windows")]
    private static bool TryAddFoundFile(
        ReadOnlySpan<uint> found,
        Span<byte> names,
        ref int length)
    {
        if ((found[0] & DirectoryAttribute) != 0)
        {
            return true;
        }

        ReadOnlySpan<char> characters;
        unsafe
        {
            characters = MemoryMarshal.Cast<uint, char>(found);
        }

        var text = characters.Slice(FoundFileNameOffset / sizeof(char), MaximumFoundNameLength);
        var end = text.IndexOf('\0');
        Span<byte> name = stackalloc byte[MaximumFoundNameLength * MaximumBytesPerCharacter];
        var nameLength = Utf8.Write(text[..Math.Max(end, 0)], name, out _);
        return TryAddName(name[..nameLength], names, ref length);
    }
}
