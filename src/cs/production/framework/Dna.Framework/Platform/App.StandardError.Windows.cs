// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class App
{
    private const int StandardErrorHandle = -12;
    private const nint InvalidHandle = -1;
    private const int MaximumConsoleLength = 5 * 1024;

    [SupportedOSPlatform("windows")]
    private static void WriteStandardErrorOnWindows(ReadOnlySpan<byte> utf8)
    {
        var handle = GetStdHandle(StandardErrorHandle);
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
        var length = StringUtf16.Write(utf8, text, out _);
        fixed (char* start = text)
        {
            unsafe
            {
                _ = WriteConsole(handle, start, (uint)length, &written, 0);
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
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteConsoleW")]
    private static unsafe partial int WriteConsole(
        nint handle,
        char* text,
        uint length,
        uint* written,
        nint reserved);
}
