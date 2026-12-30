// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int StandardErrorDescriptor = 2;

    public static void WriteStandardError(ReadOnlySpan<byte> utf8)
    {
        if (TargetPlatform.IsWindows)
        {
            WriteStandardErrorOnWindows(utf8);
        }
        else if (TargetPlatform.IsUnix)
        {
            WriteOnUnix(StandardErrorDescriptor, utf8);
        }
        else if (TargetPlatform.IsBrowser)
        {
            WriteStandardErrorInBrowser(utf8);
        }
    }
}
