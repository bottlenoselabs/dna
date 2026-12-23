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

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateThread")]
    public static unsafe partial nint CreateThread(
        nint attributes,
        nuint stackSize,
        delegate* unmanaged<nint, uint> function,
        nint argument,
        uint flags,
        uint* id);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThread")]
    public static safe partial nint GetCurrentThread();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetThreadInformation")]
    public static unsafe partial int SetThreadInformation(
        nint thread,
        int informationClass,
        void* information,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WaitForSingleObject")]
    public static safe partial uint WaitForSingleObject(
        nint handle,
        uint milliseconds);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLastError")]
    public static safe partial int GetLastError();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "Sleep")]
    public static safe partial void Sleep(uint milliseconds);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateFileW")]
    public static unsafe partial nint CreateFile(
        char* path,
        uint access,
        uint share,
        nint security,
        uint disposition,
        uint attributes,
        nint template);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "ReadFile")]
    public static unsafe partial int ReadFile(
        nint file,
        byte* buffer,
        uint count,
        uint* read,
        FileOverlapped* overlapped);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetFileSizeEx")]
    public static unsafe partial int GetFileSizeEx(
        nint file,
        long* size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetFileAttributesW")]
    public static unsafe partial uint GetFileAttributes(char* path);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateDirectoryW")]
    public static unsafe partial int CreateDirectory(
        char* path,
        nint security);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetModuleFileNameW")]
    public static unsafe partial uint GetModuleFileName(
        nint module,
        char* path,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindFirstChangeNotificationW")]
    public static unsafe partial nint FindFirstChangeNotification(
        char* path,
        int isWatchingSubtree,
        uint filter);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindNextChangeNotification")]
    public static safe partial int FindNextChangeNotification(nint notification);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindCloseChangeNotification")]
    public static safe partial int FindCloseChangeNotification(nint notification);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateEventW")]
    public static safe partial nint CreateEvent(
        nint attributes,
        int isManualReset,
        int isSignaled,
        nint name);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetEvent")]
    public static safe partial int SetEvent(nint handle);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WaitForMultipleObjects")]
    public static unsafe partial uint WaitForMultipleObjects(
        uint count,
        nint* handles,
        int isWaitingForAll,
        uint milliseconds);
}
