// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    private const int StandardError = 2;

    [UnsupportedOSPlatform("windows")]
    private static void WriteOnUnix(ReadOnlySpan<byte> utf8)
    {
        fixed (byte* start = utf8)
        {
            nint written = 0;
            while (written < utf8.Length)
            {
                unsafe
                {
                    var count = WriteFile(StandardError, start + written, utf8.Length - written);
                    if (count <= 0)
                    {
                        return;
                    }

                    written += count;
                }
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    private static unsafe partial nint WriteFile(
        int descriptor,
        byte* buffer,
        nint count);
}
