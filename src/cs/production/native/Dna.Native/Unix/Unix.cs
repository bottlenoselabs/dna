// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

internal static partial class Unix
{
    private const int ReadOnlyFlag = 0;
    private const int CloseOnExecFlagOnLinux = 0x80000;
    private const int CloseOnExecFlagOnMacOS = 0x1000000;
    private const int MaximumPathLength = 1024;
    private const int MaximumFunctionNameLength = 256;
    private const int MaximumVariableNameLength = 64;
    private const int BindNowFlag = 2;
    private const int LocalFlagOnMacOS = 4;

    public static int OpenFileToRead(ReadOnlySpan<byte> path)
    {
        if (path.Length > MaximumPathLength)
        {
            return -1;
        }

        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return OpenFile(pathBytes, ReadOnlyFlag | (TargetPlatform.IsMacOS ? CloseOnExecFlagOnMacOS : CloseOnExecFlagOnLinux));
            }
        }
    }

    public static int ReadFileAt(
        int descriptor,
        Span<byte> destination,
        long offset)
    {
        var length = 0;
        fixed (byte* start = destination)
        {
            while (length < destination.Length)
            {
                unsafe
                {
                    var count = ReadPart(descriptor, start + length, destination.Length - length, offset + length);
                    if (count < 0)
                    {
                        return -1;
                    }

                    if (count == 0)
                    {
                        return length;
                    }

                    length += (int)count;
                }
            }
        }

        return length;
    }

    public static int ReadFile(ReadOnlySpan<byte> path, Span<byte> destination)
    {
        var descriptor = OpenFileToRead(path);
        if (descriptor < 0)
        {
            return -1;
        }

        var length = ReadFileAt(descriptor, destination, 0);
        _ = CloseDescriptor(descriptor);
        return length;
    }

    public static nint OpenLibrary(ReadOnlySpan<byte> path)
    {
        if (path.Length > MaximumPathLength)
        {
            return 0;
        }

        Span<byte> terminated = stackalloc byte[MaximumPathLength + 1];
        path.CopyTo(terminated);
        terminated[path.Length] = 0;
        var flags = TargetPlatform.IsMacOS ? BindNowFlag | LocalFlagOnMacOS : BindNowFlag;
        fixed (byte* pathBytes = terminated)
        {
            unsafe
            {
                return OpenLibrary(pathBytes, flags);
            }
        }
    }

    public static nint FindFunction(nint library, ReadOnlySpan<byte> name)
    {
        if (name.Length > MaximumFunctionNameLength)
        {
            return 0;
        }

        Span<byte> terminated = stackalloc byte[MaximumFunctionNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* nameBytes = terminated)
        {
            unsafe
            {
                return FindSymbol(library, nameBytes);
            }
        }
    }

    public static ReadOnlySpan<byte> GetEnvironmentVariable(ReadOnlySpan<byte> name)
    {
        if (name.Length > MaximumVariableNameLength)
        {
            return default;
        }

        Span<byte> terminated = stackalloc byte[MaximumVariableNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* nameBytes = terminated)
        {
            unsafe
            {
                var value = GetEnvironmentVariable(nameBytes);
                return value == null ? default : MemoryMarshal.CreateReadOnlySpanFromNullTerminated(value);
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "getenv")]
    private static unsafe partial byte* GetEnvironmentVariable(byte* name);

    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    public static unsafe partial int OpenFile(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    public static unsafe partial nint WriteDescriptor(
        int descriptor,
        byte* buffer,
        nint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "gettimeofday")]
    public static unsafe partial int ReadClock(ClockTime* time, nint timeZone);

    [LibraryImport(NativeLibraries.C, EntryPoint = "localtime_r")]
    public static unsafe partial nint ConvertToLocalTime(long* seconds, CalendarTime* time);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    public static safe partial int CloseDescriptor(int descriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getentropy")]
    public static unsafe partial int GetRandom(byte* destination, nuint destinationSize);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getpagesize")]
    public static safe partial int GetPageSize();

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mmap")]
    public static unsafe partial byte* MapMemory(
        byte* address,
        nuint size,
        int protection,
        int flags,
        int descriptor,
        long offset);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mprotect")]
    public static unsafe partial int ProtectMemory(
        byte* address,
        nuint size,
        int protection);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "munmap")]
    public static unsafe partial int UnmapMemory(byte* address, nuint size);

    [LibraryImport(NativeLibraries.C, EntryPoint = "pread")]
    private static unsafe partial nint ReadPart(
        int descriptor,
        byte* buffer,
        nint count,
        long offset);

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlopen")]
    private static unsafe partial nint OpenLibrary(byte* path, int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "dlsym")]
    private static unsafe partial nint FindSymbol(nint library, byte* name);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_init")]
    public static unsafe partial int InitializeThreadAttributes(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_destroy")]
    public static unsafe partial int DestroyThreadAttributes(ThreadAttributes* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_attr_setstacksize")]
    public static unsafe partial int SetThreadStackSize(
        ThreadAttributes* attributes,
        nuint size);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_create")]
    public static unsafe partial int CreateThread(
        nint* thread,
        ThreadAttributes* attributes,
        delegate* unmanaged<nint, nint> function,
        nint argument);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_join")]
    public static safe partial int JoinThread(
        nint thread,
        nint result);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    public static unsafe partial int Sleep(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    public static unsafe partial int CreateFile(
        byte* path,
        int mode);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "fsync")]
    public static safe partial int FlushDescriptor(int descriptor);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "fcntl")]
    public static safe partial int ControlFile(int descriptor, int command);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "rename")]
    public static unsafe partial int MoveFile(byte* path, byte* newPath);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "unlink")]
    public static unsafe partial int DeleteFile(byte* path);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "access")]
    public static unsafe partial int CheckAccess(
        byte* path,
        int mode);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    public static safe partial long SeekFile(
        int descriptor,
        long offset,
        int whence);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    public static unsafe partial int CreateDirectory(
        byte* path,
        int mode);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    public static unsafe partial nint OpenDirectory(byte* path);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "readdir")]
    public static unsafe partial byte* ReadDirectory(nint directory);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    public static safe partial int CloseDirectory(nint directory);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "readlink")]
    public static unsafe partial nint ReadLink(
        byte* path,
        byte* destination,
        nint size);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pipe")]
    public static unsafe partial int CreatePipe(int* descriptors);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "ioctl")]
    public static safe partial int ControlDescriptor(int descriptor, nuint request);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnp")]
    public static unsafe partial int CreateProcess(
        int* process,
        byte* name,
        nint* actions,
        nint* attributes,
        byte** arguments,
        byte** environment);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "waitpid")]
    public static unsafe partial int WaitForProcess(
        int process,
        int* status,
        int flags);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_init")]
    public static unsafe partial int InitializeProcessAttributes(nint* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_destroy")]
    public static unsafe partial int DestroyProcessAttributes(nint* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_setflags")]
    public static unsafe partial int SetProcessFlags(nint* attributes, short flags);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_setsigdefault")]
    public static unsafe partial int SetProcessDefaultSignals(nint* attributes, nuint* signals);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_init")]
    public static unsafe partial int InitializeProcessFileActions(nint* actions);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_destroy")]
    public static unsafe partial int DestroyProcessFileActions(nint* actions);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_adddup2")]
    public static unsafe partial int AddDuplicateDescriptorAction(
        nint* actions,
        int descriptor,
        int newDescriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_addclose")]
    public static unsafe partial int AddCloseDescriptorAction(nint* actions, int descriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "kill")]
    public static safe partial int SendSignal(int process, int signal);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "signal")]
    public static safe partial nint SetSignalAction(int signal, nint action);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "read")]
    public static unsafe partial nint ReadDescriptor(
        int descriptor,
        void* buffer,
        nuint count);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "poll")]
    public static unsafe partial int WaitForDescriptors(
        PollDescriptor* descriptors,
        nuint count,
        int timeout);
}
