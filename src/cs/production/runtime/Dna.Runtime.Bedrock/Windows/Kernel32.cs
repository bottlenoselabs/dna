// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Kernel32
{
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteFile")]
    public static unsafe partial int WriteFile(
        nint file,
        byte* buffer,
        uint count,
        uint* written,
        nint overlapped);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CloseHandle")]
    public static safe partial int CloseHandle(nint handle);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThreadId")]
    public static safe partial uint GetCurrentThreadId();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalAlloc")]
    public static safe partial nint GlobalAlloc(uint flags, nuint bytes);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalLock")]
    public static safe partial nint GlobalLock(nint memory);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalUnlock")]
    public static safe partial int GlobalUnlock(nint memory);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalFree")]
    public static safe partial nint GlobalFree(nint memory);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "LoadLibraryW")]
    public static unsafe partial nint LoadLibrary(char* path);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetProcAddress")]
    public static unsafe partial nint GetProcAddress(nint library, byte* name);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLargePageMinimum")]
    public static safe partial nuint GetLargePageMinimum();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetSystemInfo")]
    public static unsafe partial void GetSystemInfo(SystemInfo* info);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalMemoryStatusEx")]
    public static unsafe partial int GlobalMemoryStatusEx(MemoryStatusEx* status);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLogicalProcessorInformationEx")]
    public static unsafe partial int GetLogicalProcessorInformationEx(
        int relationship,
        byte* buffer,
        uint* length);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetConsoleCtrlHandler")]
    public static unsafe partial int SetConsoleControlHandler(
        delegate* unmanaged<uint, int> handler,
        int isAdded);
}
