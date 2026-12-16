// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class VulkanLoader
{
    public const int MaximumNameLength = 127;

    public static nint GetFunction(nint instance, ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[MaximumNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* namePointer = terminated)
        {
            unsafe
            {
                if (OperatingSystem.IsWindows())
                {
                    return GetInstanceFunctionOnWindows(instance, namePointer);
                }

                return OperatingSystem.IsMacOS()
                    ? GetInstanceFunctionOnMacOS(instance, namePointer)
                    : GetInstanceFunctionOnLinux(instance, namePointer);
            }
        }
    }

    [LibraryImport(NativeLibraries.VulkanOnWindows, EntryPoint = "vkGetInstanceProcAddr")]
    private static unsafe partial nint GetInstanceFunctionOnWindows(nint instance, byte* name);

    [LibraryImport(NativeLibraries.VulkanOnLinux, EntryPoint = "vkGetInstanceProcAddr")]
    private static unsafe partial nint GetInstanceFunctionOnLinux(nint instance, byte* name);

    [LibraryImport(NativeLibraries.VulkanOnMacOS, EntryPoint = "vkGetInstanceProcAddr")]
    private static unsafe partial nint GetInstanceFunctionOnMacOS(nint instance, byte* name);
}
