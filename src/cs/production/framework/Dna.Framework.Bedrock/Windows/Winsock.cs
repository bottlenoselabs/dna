// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Winsock
{
    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "WSAStartup")]
    public static unsafe partial int Start(ushort version, byte* information);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "WSACleanup")]
    public static safe partial int Stop();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "WSAGetLastError")]
    public static safe partial int GetLastError();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "WSASocketW")]
    public static safe partial nint CreateSocket(
        int family,
        int type,
        int protocol,
        nint protocolInformation,
        uint group,
        uint flags);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "closesocket")]
    public static safe partial int CloseSocket(nint socket);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "ioctlsocket")]
    public static unsafe partial int ControlSocket(
        nint socket,
        int request,
        uint* value);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "setsockopt")]
    public static unsafe partial int SetSocketOption(
        nint socket,
        int level,
        int option,
        byte* value,
        int valueSize);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "bind")]
    public static unsafe partial int BindSocket(
        nint socket,
        SocketAddress* address,
        int addressSize);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "getsockname")]
    public static unsafe partial int GetSocketAddress(
        nint socket,
        SocketAddress* address,
        int* addressSize);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "sendto")]
    public static unsafe partial int SendTo(
        nint socket,
        byte* bytes,
        int count,
        int flags,
        SocketAddress* to,
        int addressSize);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Winsock, EntryPoint = "recvfrom")]
    public static unsafe partial int ReceiveFrom(
        nint socket,
        byte* bytes,
        int count,
        int flags,
        SocketAddress* from,
        int* addressSize);
}
