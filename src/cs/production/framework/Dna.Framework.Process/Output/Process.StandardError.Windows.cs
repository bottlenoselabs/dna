// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int StandardErrorNumber = -12;
    private const nint InvalidHandle = -1;
    private const int MaximumConsoleLength = 5 * 1024;

    [SupportedOSPlatform("windows")]
    private static void WriteStandardErrorOnWindows(ReadOnlySpan<byte> utf8)
    {
        var handle = Kernel32.GetStandardHandle(StandardErrorNumber);
        if (handle is 0 or InvalidHandle)
        {
            return;
        }

        uint mode;
        uint written;
        unsafe
        {
            if (Kernel32.GetConsoleMode(handle, &mode) == 0)
            {
                fixed (byte* start = utf8)
                {
                    _ = Kernel32.WriteHandle(handle, start, (uint)utf8.Length, &written, 0);
                }

                return;
            }
        }

        Span<char> text = stackalloc char[MaximumConsoleLength];
        var length = Utf16.Write(utf8, text, out _);
        fixed (char* start = text)
        {
            unsafe
            {
                _ = Kernel32.WriteConsole(handle, start, (uint)length, &written, 0);
            }
        }
    }
}
