// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const uint UserInteractive = 0x21;
    private const uint Utility = 0x11;

    [SupportedOSPlatform("macos")]
    private static void SetCurrentWorkOnMacOS(ThreadWork work)
    {
        var qualityOfService = work == ThreadWork.Background ? Utility : UserInteractive;
        _ = MacOS.SetThreadQualityOfService(qualityOfService, 0);
    }

    [SupportedOSPlatform("macos")]
    private static ulong GetCurrentIdOnMacOS()
    {
        ulong id = 0;
        unsafe
        {
            _ = MacOS.GetThreadId(0, &id);
        }

        return id;
    }
}
