// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;
using System.Text.Unicode;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    private const int WindowsStandardError = -12;
    private const nint InvalidHandle = -1;

    [SupportedOSPlatform("windows")]
    private static void WriteOnWindows(ReadOnlySpan<byte> utf8)
    {
        unsafe
        {
            var handle = GetStdHandle(WindowsStandardError);
            if (handle is 0 or InvalidHandle)
            {
                return;
            }

            uint mode;
            uint written;
            if (GetConsoleMode(handle, &mode) == 0)
            {
                fixed (byte* start = utf8)
                {
                    _ = WriteWindowsFile(handle, start, (uint)utf8.Length, &written, 0);
                }

                return;
            }

            Span<char> text = stackalloc char[LogLine.MaximumLength];
            _ = Utf8.ToUtf16(utf8, text, out _, out var length);
            fixed (char* start = text)
            {
                _ = WriteConsole(handle, start, (uint)length, &written, 0);
            }
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "GetStdHandle")]
    private static safe partial nint GetStdHandle(int standardHandle);

    [LibraryImport("kernel32.dll", EntryPoint = "GetConsoleMode")]
    private static unsafe partial int GetConsoleMode(nint handle, uint* mode);

    [LibraryImport("kernel32.dll", EntryPoint = "WriteFile")]
    private static unsafe partial int WriteWindowsFile(
        nint handle,
        byte* buffer,
        uint count,
        uint* written,
        nint overlapped);

    [LibraryImport("kernel32.dll", EntryPoint = "WriteConsoleW")]
    private static unsafe partial int WriteConsole(
        nint handle,
        char* text,
        uint length,
        uint* written,
        nint reserved);
}
