// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class MetalMessages
{
    private const string RuntimeLibrary = "/usr/lib/libobjc.A.dylib";

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLSize size);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLClearColor color);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        MTLSize size0,
        MTLSize size1);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        double value);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        MTLRegion region,
        nint argument2);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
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

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2,
        nint argument3,
        nint argument4);
}
