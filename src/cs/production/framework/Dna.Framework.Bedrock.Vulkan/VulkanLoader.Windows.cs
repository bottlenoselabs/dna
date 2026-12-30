// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class VulkanLoader
{
    private const uint OnlyFromSystemFolder = 0x0800;
    private const int LibraryNameCapacity = 16;

    [SupportedOSPlatform("windows")]
    private static nint FindOnWindows()
    {
        Span<char> path = stackalloc char[LibraryNameCapacity];
        path.Clear();
        _ = Utf16.Write("vulkan-1.dll"u8, path[..^1], out _);
        fixed (char* pathPointer = path)
        fixed (byte* name = "vkGetInstanceProcAddr\0"u8)
        {
            unsafe
            {
                var library = Kernel32.OpenLibrary(pathPointer, 0, OnlyFromSystemFolder);
                return library == 0 ? 0 : Kernel32.FindFunction(library, name);
            }
        }
    }
}
