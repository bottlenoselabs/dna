// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleSurfaces
{
    private static nint SetObjectForKey { get; } = ObjectiveC.Selector("setObject:forKey:"u8);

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
        Set(plane, "IOSurfacePlaneBytesPerElement"u8, GpuTexture.BytesPerPixel);
        var planes = Objects.New("NSMutableArray"u8);
        for (var i = 0; i < planeCount; i++)
        {
            ObjectiveC.SendVoid(planes, AddObject, plane);
        }

        var properties = Objects.New("NSMutableDictionary"u8);
        Set(properties, "IOSurfaceWidth"u8, width);
        Set(properties, "IOSurfaceHeight"u8, height);
        SetObject(properties, "IOSurfacePlaneInfo"u8, planes);
        var surface = SharedSurfaces.Create(properties);
        Objects.Release(properties);
        Objects.Release(planes);
        Objects.Release(plane);
        ObjectiveC.PopAutoreleasePool(pool);
        return surface;
    }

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
}
