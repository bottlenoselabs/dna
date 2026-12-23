// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    private const int WindowsStandardError = -12;
    private const uint Utf8CodePage = 65001;
    private const nint InvalidHandle = -1;
    private const int MaximumConsoleLength = 5 * 1024;

    [SupportedOSPlatform("windows")]
    private static void WriteOnWindows(ReadOnlySpan<byte> utf8)
    {
        var handle = GetStdHandle(WindowsStandardError);
        if (handle is 0 or InvalidHandle)
        {
            return;
        }

        uint mode;
        uint written;
        unsafe
        {
            if (GetConsoleMode(handle, &mode) == 0)
            {
                fixed (byte* start = utf8)
                {
                    _ = Kernel32.WriteFile(handle, start, (uint)utf8.Length, &written, 0);
                }

                return;
            }
        }

        Span<char> text = stackalloc char[MaximumConsoleLength];
        var part = utf8[..Math.Min(utf8.Length, text.Length)];
        fixed (byte* partStart = part)
        {
            fixed (char* start = text)
            {
                unsafe
                {
                    var length = ConvertToUtf16(Utf8CodePage, 0, partStart, part.Length, start, text.Length);
                    _ = WriteConsole(handle, start, (uint)length, &written, 0);
                }
            }
        }
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetStdHandle")]
    private static safe partial nint GetStdHandle(int standardHandle);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetConsoleMode")]
    private static unsafe partial int GetConsoleMode(nint handle, uint* mode);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "MultiByteToWideChar")]
    private static unsafe partial int ConvertToUtf16(
        uint codePage,
        uint flags,
        byte* utf8,
        int utf8Length,
        char* text,
        int textLength);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteConsoleW")]
    private static unsafe partial int WriteConsole(
        nint handle,
        char* text,
        uint length,
        uint* written,
        nint reserved);
}
