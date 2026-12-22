// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const ulong OnlyIdInBrowser = 1;

    [SupportedOSPlatform("browser")]
    private static void SleepInBrowser(ThreadSleepTime time)
    {
        unsafe
        {
            _ = SleepForInBrowser(&time, null);
        }
    }

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    private static unsafe partial int SleepForInBrowser(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);
}
