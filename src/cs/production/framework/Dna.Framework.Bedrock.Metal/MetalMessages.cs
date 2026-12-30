// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class MetalMessages
{
    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLSize size);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLClearColor color);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLViewport viewport);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLSize size0,
        MTLSize size1);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        double value);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        MTLRegion region,
        nint argument2);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint sourceBuffer,
        nint sourceOffset,
        nint bytesPerRow,
        nint bytesPerImage,
        MTLSize size,
        nint texture,
        nint slice,
        nint level,
        MTLOrigin origin);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint texture,
        nint slice,
        nint level,
        MTLOrigin origin,
        MTLSize size,
        nint destinationBuffer,
        nint destinationOffset,
        nint bytesPerRow,
        nint bytesPerImage);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2,
        nint argument3,
        nint argument4);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2,
        nint argument3,
        nint argument4,
        nint argument5);
}
