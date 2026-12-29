// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class VulkanLoader
{
    public const int MaximumNameLength = 127;

    private static delegate* unmanaged<nint, byte*, nint> _getInstanceFunction;

    public static bool Load()
    {
        if (_getInstanceFunction != null)
        {
            return true;
        }

        nint function = 0;
        if (TargetPlatform.IsWindows)
        {
            function = FindOnWindows();
        }
        else if (TargetPlatform.IsLinux)
        {
            function = Find("libvulkan.so.1"u8);
        }
        else if (TargetPlatform.IsMacOS)
        {
            function = Find("/usr/local/lib/libvulkan.1.dylib"u8);
        }

        _getInstanceFunction = (delegate* unmanaged<nint, byte*, nint>)function;
        return _getInstanceFunction != null;
    }

    public static nint GetFunction(nint instance, ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[MaximumNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* namePointer = terminated)
        {
            unsafe
            {
                return _getInstanceFunction(instance, namePointer);
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static nint Find(ReadOnlySpan<byte> path)
    {
        var library = Unix.OpenLibrary(path);
        return library == 0 ? 0 : Unix.FindFunction(library, "vkGetInstanceProcAddr"u8);
    }
}
