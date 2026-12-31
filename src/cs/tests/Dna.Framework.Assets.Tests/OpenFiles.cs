// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using SystemProcess = System.Diagnostics.Process;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class OpenFiles
{
    public static int Count()
    {
        if (TargetPlatform.IsWindows)
        {
            using var process = SystemProcess.GetCurrentProcess();
            return process.HandleCount;
        }

        return Directory.GetFileSystemEntries("/dev/fd").Length;
    }
}
