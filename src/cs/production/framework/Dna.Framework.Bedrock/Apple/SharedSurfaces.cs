// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static partial class SharedSurfaces
{
    private static uint Task { get; } = GetTask();

    public static bool LendToNextProgram(uint port)
    {
        unsafe
        {
            return RegisterPorts(Task, &port, port == 0 ? 0U : 1U) == 0;
        }
    }

    public static uint GetLent()
    {
        unsafe
        {
            uint* ports;
            uint count;
            if (LookUpPorts(Task, &ports, &count) != 0 || count == 0)
            {
                return 0;
            }

            var port = ports[0];
            _ = FreeMemory(Task, (nuint)ports, count * sizeof(uint));
            return port;
        }
    }

    public static void DestroyPort(uint port)
    {
        if (port != 0)
        {
            _ = DeallocatePort(Task, port);
        }
    }

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceCreate")]
    public static safe partial nint Create(nint properties);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceCreateMachPort")]
    public static safe partial uint CreatePort(nint surface);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceLookupFromMachPort")]
    public static safe partial nint FindByPort(uint port);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceGetWidth")]
    public static safe partial nint GetWidth(nint surface);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceGetHeight")]
    public static safe partial nint GetHeight(nint surface);

    [LibraryImport(NativeLibraries.System, EntryPoint = "task_self_trap")]
    private static safe partial uint GetTask();

    [LibraryImport(NativeLibraries.System, EntryPoint = "mach_ports_register")]
    private static unsafe partial int RegisterPorts(
        uint task,
        uint* ports,
        uint count);

    [LibraryImport(NativeLibraries.System, EntryPoint = "mach_ports_lookup")]
    private static unsafe partial int LookUpPorts(
        uint task,
        uint** ports,
        uint* count);

    [LibraryImport(NativeLibraries.System, EntryPoint = "mach_port_deallocate")]
    private static safe partial int DeallocatePort(uint task, uint port);

    [LibraryImport(NativeLibraries.System, EntryPoint = "vm_deallocate")]
    private static safe partial int FreeMemory(
        uint task,
        nuint address,
        nuint size);
}
