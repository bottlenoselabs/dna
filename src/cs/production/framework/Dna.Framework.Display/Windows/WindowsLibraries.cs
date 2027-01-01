// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsLibraries
{
    private const uint OnlyFromSystemFolder = 0x0800;
    private const int LibraryNameCapacity = 16;

    public static nint Open(ReadOnlySpan<byte> fileName)
    {
        Span<char> name = stackalloc char[LibraryNameCapacity];
        name.Clear();
        _ = Utf16.Write(fileName, name[..^1], out _);
        fixed (char* namePointer = name)
        {
            unsafe
            {
                return Kernel32.OpenLibrary(namePointer, 0, OnlyFromSystemFolder);
            }
        }
    }
}
