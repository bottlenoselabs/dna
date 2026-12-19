// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const long GetThreadIdCallOnArm64 = 178;
    private const long GetThreadIdCallOnX64 = 186;
    private const int PriorityOfProcess = 0;
    private const int CallingThread = 0;
    private const int BackgroundNiceValue = 10;

    private static int GetCurrentIdOnLinux()
    {
        var call = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? GetThreadIdCallOnArm64 : GetThreadIdCallOnX64;
        return (int)Linux.SystemCall(call);
    }

    private static void SetCurrentWorkOnLinux(ThreadWork work)
    {
        if (work == ThreadWork.Background)
        {
            _ = SetPriorityOnLinux(PriorityOfProcess, CallingThread, BackgroundNiceValue);
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "setpriority")]
    private static safe partial int SetPriorityOnLinux(
        int which,
        int who,
        int niceValue);

    [LibraryImport(NativeLibraries.C, EntryPoint = "getpid")]
    private static safe partial int GetProcessIdOnLinux();
}
