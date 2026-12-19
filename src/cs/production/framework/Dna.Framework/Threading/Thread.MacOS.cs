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
        _ = SetQualityOfServiceOnMacOS(qualityOfService, 0);
    }

    [SupportedOSPlatform("macos")]
    private static ulong GetCurrentIdOnMacOS()
    {
        ulong id = 0;
        unsafe
        {
            _ = GetThreadIdOnMacOS(0, &id);
        }

        return id;
    }

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_main_np")]
    private static safe partial int IsMainOnMacOS();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_set_qos_class_self_np")]
    private static safe partial int SetQualityOfServiceOnMacOS(
        uint qualityOfService,
        int relativePriority);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_threadid_np")]
    private static unsafe partial int GetThreadIdOnMacOS(
        nint thread,
        ulong* id);
}
