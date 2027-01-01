// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    private const long FutexCallOnArm64 = 98;
    private const long FutexCallOnX64 = 202;
    private const long WaitPrivately = 128;
    private const long WakePrivately = 129;

    [SupportedOSPlatform("linux")]
    private static long FutexCall => RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? FutexCallOnArm64 : FutexCallOnX64;

    [SupportedOSPlatform("linux")]
    private static void WaitOnLinux(
        int* address,
        int value)
    {
        _ = Linux.SystemCall(FutexCall, (long)address, WaitPrivately, value, 0);
    }

    [SupportedOSPlatform("linux")]
    private static void WakeOnLinux(
        int* address,
        int count)
    {
        _ = Linux.SystemCall(FutexCall, (long)address, WakePrivately, count, 0);
    }
}
