// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static partial class ThreadPriorities
{
    private const int UserInteractiveOnMacOS = 0x21;
    private const int UtilityOnMacOS = 0x11;
    private const int BackgroundNiceValueOnLinux = 10;
    private const int PriorityOfProcessOnLinux = 0;
    private const int CallingThreadOnLinux = 0;

    public static int Background
    {
        get
        {
            return TargetPlatform.IsMacOS ? UtilityOnMacOS : BackgroundNiceValueOnLinux;
        }
    }

    public static int GetFrame()
    {
        return TargetPlatform.IsMacOS ? UserInteractiveOnMacOS : GetCurrent();
    }

    public static int GetCurrent()
    {
        if (TargetPlatform.IsMacOS)
        {
            return GetQualityOfServiceOnMacOS();
        }

        return TargetPlatform.IsLinux
            ? GetNiceValueOnLinux(PriorityOfProcessOnLinux, CallingThreadOnLinux)
            : GetPriorityOnWindows(GetCurrentOnWindows());
    }

    [LibraryImport("libc", EntryPoint = "qos_class_self")]
    private static safe partial int GetQualityOfServiceOnMacOS();

    [LibraryImport("libc", EntryPoint = "getpriority")]
    private static safe partial int GetNiceValueOnLinux(
        int which,
        int who);

    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThread")]
    private static safe partial nint GetCurrentOnWindows();

    [LibraryImport("kernel32.dll", EntryPoint = "GetThreadPriority")]
    private static safe partial int GetPriorityOnWindows(nint thread);
}
