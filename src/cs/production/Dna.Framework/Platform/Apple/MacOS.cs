// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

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

        return StringUtf8.ReadInteger(version, out int major) > 0 ? major : 0;
    }

    [LibraryImport(NativeLibraries.System, EntryPoint = "sysctlbyname")]
    private static unsafe partial int SysctlByName(
        byte* name,
        void* value,
        nuint* size,
        void* newValue,
        nuint newSize);
}
