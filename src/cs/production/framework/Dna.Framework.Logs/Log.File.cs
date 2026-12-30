// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Log
{
    internal const long MaximumFileBytes = 10 * 1024 * 1024;

    internal static bool HasFile => State.File != 0;

    internal static void StartFile(nint file)
    {
        ref var state = ref State;
        state.File = file;
        state.FileBytes = 0;
        Process.LogFile = file;
    }

    internal static void ShareFile()
    {
        Process.LogFile = State.File;
    }

    private static void WriteFile(ReadOnlySpan<byte> line)
    {
        var end = Interlocked.Add(ref State.FileBytes, line.Length);
        if (end <= MaximumFileBytes)
        {
            Process.WriteLogFile(line);
        }
        else if (end - line.Length <= MaximumFileBytes)
        {
            Process.WriteLogFile("The log is full, so the lines from here on are left out.\n"u8);
        }
    }
}
