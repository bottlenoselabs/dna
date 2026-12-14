// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    public static void Write(ReadOnlySpan<byte> utf8)
    {
        if (OperatingSystem.IsWindows())
        {
            WriteOnWindows(utf8);
        }
        else
        {
            WriteOnUnix(utf8);
        }
    }
}
