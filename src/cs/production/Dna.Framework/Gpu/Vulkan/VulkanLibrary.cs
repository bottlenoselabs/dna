// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class VulkanLibrary
{
    private const int MaximumNameLength = 127;
    private const int LoadNow = 2;

    private static nint _library;
    private static delegate* unmanaged<nint, byte*, nint> _getInstanceProcAddr;

    public static bool Load()
    {
        if (_library != 0)
        {
            return true;
        }

        if (OperatingSystem.IsWindows())
        {
            _library = OpenLibrary("vulkan-1.dll"u8);
        }
        else if (OperatingSystem.IsMacOS())
        {
            _library = OpenLibrary("libvulkan.1.dylib"u8);
            if (_library == 0)
            {
                _library = OpenLibrary("/opt/homebrew/lib/libvulkan.1.dylib"u8);
            }

            if (_library == 0)
            {
                _library = OpenLibrary("/usr/local/lib/libvulkan.1.dylib"u8);
            }
        }
        else
        {
            _library = OpenLibrary("libvulkan.so.1"u8);
        }

        if (_library == 0)
        {
            return false;
        }

        _getInstanceProcAddr = (delegate* unmanaged<nint, byte*, nint>)FindSymbol(_library, "vkGetInstanceProcAddr"u8);
        return _getInstanceProcAddr != null;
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
                return _getInstanceProcAddr(instance, namePointer);
            }
        }
    }

    private static nint OpenLibrary(ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[MaximumNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* namePointer = terminated)
        {
            unsafe
            {
                return OperatingSystem.IsWindows() ? LoadLibrary(namePointer) : OpenUnixLibrary(namePointer, LoadNow);
            }
        }
    }

    private static nint FindSymbol(nint library, ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[MaximumNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* namePointer = terminated)
        {
            unsafe
            {
                return OperatingSystem.IsWindows() ? GetProcAddress(library, namePointer) : FindUnixSymbol(library, namePointer);
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlopen")]
    private static unsafe partial nint OpenUnixLibrary(byte* path, int mode);

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlsym")]
    private static unsafe partial nint FindUnixSymbol(nint library, byte* name);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "LoadLibraryA")]
    private static unsafe partial nint LoadLibrary(byte* name);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetProcAddress")]
    private static unsafe partial nint GetProcAddress(nint library, byte* name);
}
