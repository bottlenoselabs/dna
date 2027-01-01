// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

internal static partial class Kernel32
{
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteFile")]
    public static unsafe partial int WriteHandle(
        nint handle,
        byte* buffer,
        uint count,
        uint* written,
        nint overlapped);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CloseHandle")]
    public static safe partial int CloseHandle(nint handle);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetSystemTimePreciseAsFileTime")]
    public static unsafe partial void ReadPreciseTime(long* fileTime);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FileTimeToLocalFileTime")]
    public static unsafe partial int ConvertToLocalFileTime(long* fileTime, long* localFileTime);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThreadId")]
    public static safe partial uint GetCurrentThreadId();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalAlloc")]
    public static safe partial nint AllocateGlobalMemory(uint flags, nuint bytes);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalLock")]
    public static safe partial nint LockGlobalMemory(nint memory);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalUnlock")]
    public static safe partial int UnlockGlobalMemory(nint memory);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalFree")]
    public static safe partial nint FreeGlobalMemory(nint memory);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "VirtualAlloc")]
    public static unsafe partial byte* AllocateVirtualMemory(
        byte* address,
        nuint size,
        uint type,
        uint protection);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "VirtualFree")]
    public static unsafe partial int FreeVirtualMemory(
        byte* address,
        nuint size,
        uint type);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "LoadLibraryW")]
    public static unsafe partial nint OpenLibrary(char* path);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "LoadLibraryExW")]
    public static unsafe partial nint OpenLibrary(
        char* path,
        nint reserved,
        uint options);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetProcAddress")]
    public static unsafe partial nint FindFunction(nint library, byte* name);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLargePageMinimum")]
    public static safe partial nuint GetMinimumLargePageSize();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetSystemInfo")]
    public static unsafe partial void GetSystemInfo(SystemInfo* info);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalMemoryStatusEx")]
    public static unsafe partial int GetMemoryStatus(MemoryStatusEx* status);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLogicalProcessorInformationEx")]
    public static unsafe partial int GetProcessorInformation(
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
    public static safe partial uint WaitForHandle(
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
    public static unsafe partial int GetFileSize(
        nint file,
        long* size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetFileAttributesW")]
    public static unsafe partial uint GetFileAttributes(char* path);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FlushFileBuffers")]
    public static safe partial int FlushFile(nint file);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "MoveFileExW")]
    public static unsafe partial int MoveFile(
        char* path,
        char* newPath,
        uint flags);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "DeleteFileW")]
    public static unsafe partial int DeleteFile(char* path);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateDirectoryW")]
    public static unsafe partial int CreateDirectory(
        char* path,
        nint security);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetEnvironmentVariableW")]
    public static unsafe partial uint GetEnvironmentVariable(
        char* name,
        char* value,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetModuleFileNameW")]
    public static unsafe partial uint GetModuleFilePath(
        nint module,
        char* path,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindFirstFileW")]
    public static unsafe partial nint FindFirstFile(char* path, uint* found);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindNextFileW")]
    public static unsafe partial int FindNextFile(nint search, uint* found);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindClose")]
    public static safe partial int CloseSearch(nint search);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindFirstChangeNotificationW")]
    public static unsafe partial nint StartWatchingDirectory(
        char* path,
        int isWatchingSubtree,
        uint filter);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindNextChangeNotification")]
    public static safe partial int ContinueWatchingDirectory(nint notification);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindCloseChangeNotification")]
    public static safe partial int StopWatchingDirectory(nint notification);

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
    public static unsafe partial uint WaitForHandles(
        uint count,
        nint* handles,
        int isWaitingForAll,
        uint milliseconds);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetModuleHandleW")]
    public static unsafe partial nint GetModuleHandle(char* name);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentProcess")]
    public static safe partial nint GetCurrentProcess();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetProcessInformation")]
    public static unsafe partial int SetProcessInformation(
        nint process,
        int informationClass,
        void* information,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreatePipe")]
    public static unsafe partial int CreatePipe(
        nint* toRead,
        nint* toWrite,
        nint attributes,
        uint size);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "PeekNamedPipe")]
    public static unsafe partial int PeekPipe(
        nint pipe,
        byte* buffer,
        uint bufferSize,
        uint* read,
        uint* available,
        uint* left);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetHandleInformation")]
    public static safe partial int SetHandleFlags(
        nint handle,
        uint mask,
        uint flags);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetStdHandle")]
    public static safe partial nint GetStandardHandle(int number);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetConsoleWindow")]
    public static safe partial nint GetConsoleWindow();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateProcessW")]
    public static unsafe partial int CreateProcess(
        nint name,
        char* commandLine,
        nint processAttributes,
        nint threadAttributes,
        int isInheritingHandles,
        uint flags,
        nint environment,
        nint directory,
        StartupInformation* startup,
        ProcessInformation* information);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetExitCodeProcess")]
    public static unsafe partial int GetProcessExitCode(nint process, uint* exitCode);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "TerminateProcess")]
    public static safe partial int EndProcess(nint process, uint exitCode);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetUnhandledExceptionFilter")]
    public static unsafe partial nint SetCrashHandler(delegate* unmanaged<ExceptionPointers*, int> handler);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "AddVectoredExceptionHandler")]
    public static unsafe partial nint AddErrorHandler(uint isFirst, delegate* unmanaged<ExceptionPointers*, int> handler);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetThreadStackGuarantee")]
    public static unsafe partial int KeepStack(uint* bytes);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "RtlCaptureStackBackTrace")]
    public static unsafe partial ushort ReadCalls(
        uint skippedCount,
        uint count,
        nint* calls,
        uint* hash);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCurrentThreadStackLimits")]
    public static unsafe partial void GetStackLimits(nint* start, nint* end);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "RtlPcToFileHeader")]
    public static unsafe partial nint FindModule(nint address, nint* module);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "RtlLookupFunctionEntry")]
    public static unsafe partial nint FindFunctionEntry(
        nint address,
        nint* module,
        nint history);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "RtlVirtualUnwind")]
    public static unsafe partial nint ReturnFromFunction(
        uint handlerKind,
        nint module,
        nint address,
        nint functionEntry,
        ThreadRegisters* registers,
        nint* handlerData,
        nint* frame,
        nint savedRegisters);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetCommandLineW")]
    public static unsafe partial char* GetCommandLine();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetConsoleMode")]
    public static unsafe partial int GetConsoleMode(nint handle, uint* mode);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WriteConsoleW")]
    public static unsafe partial int WriteConsole(
        nint handle,
        char* text,
        uint length,
        uint* written,
        nint reserved);
}
