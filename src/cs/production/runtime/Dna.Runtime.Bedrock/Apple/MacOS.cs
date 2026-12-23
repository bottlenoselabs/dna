// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class MacOS
{
    private const int MaximumVersionLength = 32;

    [SupportedOSPlatform("macos")]
    public static int GetMajorVersion()
    {
        Span<byte> version = stackalloc byte[MaximumVersionLength];
        var size = (nuint)version.Length;
        fixed (byte* name = "kern.osproductversion\0"u8)
        {
            fixed (byte* bytes = version)
            {
                unsafe
                {
                    if (SysctlByName(name, bytes, &size, null, 0) != 0)
                    {
                        return 0;
                    }
                }
            }
        }

        return Utf8.ReadInteger(version, out int major) > 0 ? major : 0;
    }

    [LibraryImport(NativeLibraries.System, EntryPoint = "sysctlbyname")]
    public static unsafe partial int SysctlByName(
        byte* name,
        void* value,
        nuint* size,
        void* newValue,
        nuint newSize);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "mach_host_self")]
    public static safe partial uint MachHostSelf();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "host_statistics64")]
    public static unsafe partial int HostStatistics64(
        uint host,
        int flavor,
        VmStatistics64* statistics,
        uint* count);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sigaction")]
    public static unsafe partial int ChangeSignalAction(
        int signal,
        SignalAction* action,
        SignalAction* previous);
}
