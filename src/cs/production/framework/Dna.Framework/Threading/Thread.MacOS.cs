// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const uint UserInteractive = 0x21;

    private static unsafe void SetUserInteractiveOnMacOS(ThreadAttributes* attributes)
    {
        unsafe
        {
            _ = SetQualityOfServiceOnMacOS(attributes, UserInteractive, 0);
        }
    }

    private static ulong GetCurrentIdOnMacOS()
    {
        ulong id = 0;
        unsafe
        {
            _ = GetThreadIdOnMacOS(0, &id);
        }

        return id;
    }

    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_main_np")]
    private static safe partial int IsMainOnMacOS();

    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_attr_set_qos_class_np")]
    private static unsafe partial int SetQualityOfServiceOnMacOS(
        ThreadAttributes* attributes,
        uint qualityOfService,
        int relativePriority);

    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_threadid_np")]
    private static unsafe partial int GetThreadIdOnMacOS(
        nint thread,
        ulong* id);
}
