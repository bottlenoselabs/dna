// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    public static nint LogFile { get; set; }

    public static void WriteLogFile(ReadOnlySpan<byte> utf8)
    {
        if (LogFile == 0)
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            WriteLogFileOnWindows(utf8);
        }
        else if (TargetPlatform.IsUnix)
        {
            WriteOnUnix((int)LogFile, utf8);
        }
    }
}
