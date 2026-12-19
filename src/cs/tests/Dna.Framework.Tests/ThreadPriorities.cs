// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static partial class ThreadPriorities
{
    private const int UserInteractiveOnMacOS = 0x21;
    private const int UtilityOnMacOS = 0x11;
    private const int BackgroundNiceValueOnLinux = 10;
    private const int LowestOnWindows = -2;
    private const int PriorityOfProcessOnLinux = 0;
    private const int CallingThreadOnLinux = 0;

    public static int Background
    {
        get
        {
            if (OperatingSystem.IsMacOS())
            {
                return UtilityOnMacOS;
            }

            return OperatingSystem.IsLinux() ? BackgroundNiceValueOnLinux : LowestOnWindows;
        }
    }

    public static int GetFrame()
    {
        return OperatingSystem.IsMacOS() ? UserInteractiveOnMacOS : GetCurrent();
    }

    public static int GetCurrent()
    {
        if (OperatingSystem.IsMacOS())
        {
            _ = GetQualityOfServiceOnMacOS(GetSelfOnMacOS(), out var qualityOfService, out _);
            return (int)qualityOfService;
        }

        return OperatingSystem.IsLinux()
            ? GetNiceValueOnLinux(PriorityOfProcessOnLinux, CallingThreadOnLinux)
            : GetPriorityOnWindows(GetCurrentOnWindows());
    }

    [LibraryImport("libc", EntryPoint = "pthread_self")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial nint GetSelfOnMacOS();

    [LibraryImport("libc", EntryPoint = "pthread_get_qos_class_np")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int GetQualityOfServiceOnMacOS(
        nint thread,
        out uint qualityOfService,
        out int relativePriority);

    [LibraryImport("libc", EntryPoint = "getpriority")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int GetNiceValueOnLinux(
        int which,
        int who);

    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThread")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetCurrentOnWindows();

    [LibraryImport("kernel32.dll", EntryPoint = "GetThreadPriority")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetPriorityOnWindows(nint thread);
}
