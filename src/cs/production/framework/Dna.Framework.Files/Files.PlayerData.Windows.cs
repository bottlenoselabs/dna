// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int MaximumVariableNameLength = 32;

    [SupportedOSPlatform("windows")]
    private static int WritePlayerDataDirectoryOnWindows(ReadOnlySpan<byte> id, Span<byte> destination)
    {
        Span<char> name = stackalloc char[MaximumVariableNameLength + 1];
        var nameLength = Utf16.Write("LOCALAPPDATA"u8, name, out _);
        name[nameLength] = '\0';
        Span<char> text = stackalloc char[MaximumPathLength];
        uint length;
        fixed (char* nameStart = name)
        fixed (char* start = text)
        {
            unsafe
            {
                length = Kernel32.GetEnvironmentVariable(nameStart, start, (uint)text.Length);
            }
        }

        if (length == 0 || length >= text.Length)
        {
            return -1;
        }

        Span<byte> data = stackalloc byte[MaximumPathLength];
        var dataLength = Utf8.Write(text[..(int)length], data, out var isWhole);
        return isWhole ? WriteDirectory(data[..dataLength], "\\"u8, id, destination) : -1;
    }
}
