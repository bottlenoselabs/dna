// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    private const int WindowsStandardError = -12;
    private const nint InvalidHandle = -1;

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
                    _ = WriteWindowsFile(handle, start, (uint)utf8.Length, &written, 0);
                }

                return;
            }
        }

        Span<char> text = stackalloc char[LogLine.MaximumLength];
        var length = StringUtf8.Write(utf8, text, out _);
        fixed (char* start = text)
        {
            unsafe
            {
                _ = WriteConsole(handle, start, (uint)length, &written, 0);
            }
        }
    }

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetStdHandle")]
    private static safe partial nint GetStdHandle(int standardHandle);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetConsoleMode")]
    private static unsafe partial int GetConsoleMode(nint handle, uint* mode);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteFile")]
    private static unsafe partial int WriteWindowsFile(
        nint handle,
        byte* buffer,
        uint count,
        uint* written,
        nint overlapped);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteConsoleW")]
    private static unsafe partial int WriteConsole(
        nint handle,
        char* text,
        uint length,
        uint* written,
        nint reserved);
}
