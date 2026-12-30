// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class ProgramPipe
{
    [SupportedOSPlatform("windows")]
    private static int ReadOnWindows(
        nint handle,
        Span<byte> destination,
        out bool hasEnded)
    {
        Span<uint> count = stackalloc uint[1];
        fixed (uint* countStart = count)
        {
            unsafe
            {
                hasEnded = Kernel32.PeekPipe(handle, null, 0, null, countStart, null) == 0;
            }
        }

        if (hasEnded || count[0] == 0)
        {
            return 0;
        }

        var bytes = Math.Min(count[0], (uint)destination.Length);
        fixed (byte* start = destination)
        {
            fixed (uint* countStart = count)
            {
                unsafe
                {
                    hasEnded = Kernel32.ReadFile(handle, start, bytes, countStart, null) == 0;
                }
            }
        }

        return hasEnded ? 0 : (int)count[0];
    }

    [SupportedOSPlatform("windows")]
    private static bool TryWriteOnWindows(nint handle, ReadOnlySpan<byte> bytes)
    {
        uint written = 0;
        fixed (byte* start = bytes)
        {
            unsafe
            {
                _ = Kernel32.WriteHandle(handle, start, (uint)bytes.Length, &written, 0);
            }
        }

        return written == bytes.Length;
    }
}
