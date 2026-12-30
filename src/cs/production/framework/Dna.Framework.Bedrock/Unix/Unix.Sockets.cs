// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Unix
{
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "socket")]
    public static safe partial int CreateSocket(
        int family,
        int type,
        int protocol);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "bind")]
    public static unsafe partial int BindSocket(
        int descriptor,
        SocketAddress* address,
        uint addressSize);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getsockname")]
    public static unsafe partial int GetSocketAddress(
        int descriptor,
        SocketAddress* address,
        uint* addressSize);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sendto")]
    public static unsafe partial nint SendTo(
        int descriptor,
        byte* bytes,
        nuint count,
        int flags,
        SocketAddress* to,
        uint addressSize);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "recvfrom")]
    public static unsafe partial nint ReceiveFrom(
        int descriptor,
        byte* bytes,
        nuint count,
        int flags,
        SocketAddress* from,
        uint* addressSize);
}
