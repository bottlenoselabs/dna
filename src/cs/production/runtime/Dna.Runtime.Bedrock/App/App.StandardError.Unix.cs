// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void WriteStandardErrorOnUnix(ReadOnlySpan<byte> utf8)
    {
        fixed (byte* start = utf8)
        {
            nint written = 0;
            while (written < utf8.Length)
            {
                unsafe
                {
                    var count = Unix.WriteDescriptor(StandardErrorDescriptor, start + written, utf8.Length - written);
                    if (count <= 0)
                    {
                        return;
                    }

                    written += count;
                }
            }
        }
    }
}
