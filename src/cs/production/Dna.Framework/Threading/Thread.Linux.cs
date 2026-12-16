// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct Thread
{
    private const long GetThreadIdCallOnArm64 = 178;
    private const long GetThreadIdCallOnX64 = 186;

    private static int GetCurrentIdOnLinux()
    {
        var call = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? GetThreadIdCallOnArm64 : GetThreadIdCallOnX64;
        return (int)SystemCallOnLinux(call);
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    private static safe partial long SystemCallOnLinux(long call);

    [LibraryImport(NativeLibraries.C, EntryPoint = "getpid")]
    private static safe partial int GetProcessIdOnLinux();
}
