// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

[SupportedOSPlatform("macos")]
internal static partial class CoreGraphics
{
    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGMainDisplayID")]
    public static safe partial uint GetMainDisplay();

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGDisplayBounds")]
    public static safe partial CGRect GetDisplayBounds(uint display);

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGAssociateMouseAndMouseCursorPosition")]
    public static safe partial int SetPointerFollowingMouse(uint isFollowing);

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGWarpMouseCursorPosition")]
    public static safe partial int MovePointer(CGPoint position);

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGDisplayHideCursor")]
    public static safe partial int HidePointer(uint display);

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGDisplayShowCursor")]
    public static safe partial int ShowPointer(uint display);

    [LibraryImport(NativeLibraries.CoreGraphics, EntryPoint = "CGEventGetLocation")]
    public static safe partial CGPoint GetPointerPosition(nint inputEvent);
}
