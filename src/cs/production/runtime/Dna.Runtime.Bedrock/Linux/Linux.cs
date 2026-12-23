// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Linux
{
    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    public static safe partial long SystemCall(long call);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    public static safe partial long SystemCall(long call, long first);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    public static safe partial long SystemCall(
        long call,
        long first,
        long second);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    public static safe partial long SystemCall(
        long call,
        long first,
        long second,
        long third);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    public static safe partial long SystemCall(
        long call,
        long first,
        long second,
        long third,
        long fourth);

    [SupportedOSPlatform("linux")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "setpriority")]
    public static safe partial int SetPriority(
        int which,
        int who,
        int niceValue);

    [SupportedOSPlatform("linux")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getpid")]
    public static safe partial int GetProcessId();

    [SupportedOSPlatform("linux")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "read")]
    public static unsafe partial nint ReadDescriptor(
        int descriptor,
        void* buffer,
        nuint count);

    [SupportedOSPlatform("linux")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "poll")]
    public static unsafe partial int WaitForDescriptors(
        PollDescriptor* descriptors,
        nuint count,
        int timeout);
}
