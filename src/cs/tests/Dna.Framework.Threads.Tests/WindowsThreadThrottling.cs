// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static partial class WindowsThreadThrottling
{
    private const int ThreadPowerThrottling = 3;
    private const uint PowerThrottlingVersion = 1;
    private const uint ExecutionSpeedThrottling = 1;

    public static bool IsCurrentThrottled()
    {
        var throttling = new Win32PowerThrottlingState
        {
            Version = PowerThrottlingVersion
        };
        unsafe
        {
            var isRead = GetInformation(GetCurrent(), ThreadPowerThrottling, &throttling, (uint)sizeof(Win32PowerThrottlingState)) != 0;
            return isRead && throttling.StateMask == ExecutionSpeedThrottling;
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThread")]
    private static safe partial nint GetCurrent();

    [LibraryImport("kernel32.dll", EntryPoint = "GetThreadInformation")]
    private static unsafe partial int GetInformation(
        nint thread,
        int informationClass,
        void* information,
        uint size);
}
