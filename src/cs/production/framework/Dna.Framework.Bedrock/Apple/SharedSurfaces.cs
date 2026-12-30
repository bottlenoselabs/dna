// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static partial class SharedSurfaces
{
    private const int BytesPerPixel = 4;

    private static nint SetObjectForKey { get; } = ObjectiveC.Selector("setObject:forKey:"u8);

    private static uint Task { get; } = GetTask();

    private static nint AddObject { get; } = ObjectiveC.Selector("addObject:"u8);

    private static nint NumberWithInteger { get; } = ObjectiveC.Selector("numberWithInteger:"u8);

    public static nint Create(
        int width,
        int height,
        int planeCount)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var plane = Objects.New("NSMutableDictionary"u8);
        Set(plane, "IOSurfacePlaneWidth"u8, width);
        Set(plane, "IOSurfacePlaneHeight"u8, height);
        Set(plane, "IOSurfacePlaneBytesPerElement"u8, BytesPerPixel);
        var planes = Objects.New("NSMutableArray"u8);
        for (var i = 0; i < planeCount; i++)
        {
            ObjectiveC.SendVoid(planes, AddObject, plane);
        }

        var properties = Objects.New("NSMutableDictionary"u8);
        Set(properties, "IOSurfaceWidth"u8, width);
        Set(properties, "IOSurfaceHeight"u8, height);
        SetObject(properties, "IOSurfacePlaneInfo"u8, planes);
        var surface = CreateSurface(properties);
        Objects.Release(properties);
        Objects.Release(planes);
        Objects.Release(plane);
        ObjectiveC.PopAutoreleasePool(pool);
        return surface;
    }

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

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceCreateMachPort")]
    public static safe partial uint CreatePort(nint surface);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceLookupFromMachPort")]
    public static safe partial nint FindByPort(uint port);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceGetWidth")]
    public static safe partial nint GetWidth(nint surface);

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceGetHeight")]
    public static safe partial nint GetHeight(nint surface);

    private static void Set(
        nint properties,
        ReadOnlySpan<byte> name,
        int value)
    {
        SetObject(
            properties,
            name,
            ObjectiveC.Send(ObjectiveC.Class("NSNumber"u8), NumberWithInteger, value));
    }

    private static void SetObject(
        nint properties,
        ReadOnlySpan<byte> name,
        nint value)
    {
        var key = Objects.CreateString(name);
        ObjectiveC.SendVoid(properties, SetObjectForKey, value, key);
        Objects.Release(key);
    }

    [LibraryImport(NativeLibraries.IOSurface, EntryPoint = "IOSurfaceCreate")]
    private static safe partial nint CreateSurface(nint properties);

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
