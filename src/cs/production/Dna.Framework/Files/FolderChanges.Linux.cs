// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class FolderChanges
{
    private const int CloseOnExecFlag = 0x80000;
    private const uint CloseWriteMask = 0x8;
    private const uint MovedToMask = 0x80;
    private const uint CreateMask = 0x100;
    private const short ReadableEvent = 1;
    private const int WaitForever = -1;
    private const int ChangeBufferSize = 4096;
    private const long CreateChangeQueueCallOnArm64 = 26;
    private const long CreateChangeQueueCallOnX64 = 294;
    private const long AddWatchCallOnArm64 = 27;
    private const long AddWatchCallOnX64 = 254;
    private const long CreateEventCounterCallOnArm64 = 19;
    private const long CreateEventCounterCallOnX64 = 290;

    private static int _changes = -1;
    private static int _stop = -1;

    [SupportedOSPlatform("linux")]
    private static Result StartOnLinux(ReadOnlySpan<byte> folder)
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        if (WriteTerminated(folder, path) < 0)
        {
            return new Error(ErrorCode.OutOfRange, "The folder to watch for changes has no path, or one that's too long."u8);
        }

        var isArm64 = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        _changes = (int)SystemCall(isArm64 ? CreateChangeQueueCallOnArm64 : CreateChangeQueueCallOnX64, CloseOnExecFlag);
        _stop = _changes < 0 ? -1 : (int)SystemCall(isArm64 ? CreateEventCounterCallOnArm64 : CreateEventCounterCallOnX64, 0, CloseOnExecFlag);
        var watch = -1L;
        if (_stop >= 0)
        {
            fixed (byte* pathBytes = path)
            {
                unsafe
                {
                    watch = SystemCall(
                        isArm64 ? AddWatchCallOnArm64 : AddWatchCallOnX64,
                        _changes,
                        (long)pathBytes,
                        CloseWriteMask | MovedToMask | CreateMask);
                }
            }
        }

        if (watch < 0)
        {
            CloseOnLinux();
            return Error.Create(ErrorCode.NativeFunctionFailed, "The folder '{0}' couldn't be watched for changes."u8, folder);
        }

        return Result.Success;
    }

    [SupportedOSPlatform("linux")]
    private static void WakeOnLinux()
    {
        ulong one = 1;
        unsafe
        {
            _ = WriteDescriptor(_stop, &one, sizeof(ulong));
        }
    }

    private static void WatchOnLinux()
    {
        var changesDescriptor = new PollDescriptor
        {
            Descriptor = _changes,
            Events = ReadableEvent
        };
        var stopDescriptor = new PollDescriptor
        {
            Descriptor = _stop,
            Events = ReadableEvent
        };
        Span<PollDescriptor> descriptors = stackalloc PollDescriptor[2];
        Span<byte> changes = stackalloc byte[ChangeBufferSize];
        while (true)
        {
            descriptors[0] = changesDescriptor;
            descriptors[1] = stopDescriptor;
            bool isStopped;
            bool isChanged;
            fixed (PollDescriptor* start = descriptors)
            {
                unsafe
                {
                    var ready = Poll(start, 2, WaitForever);
                    isStopped = ready < 0 || start[1].ReturnedEvents != 0;
                    isChanged = start[0].ReturnedEvents != 0;
                }
            }

            if (isStopped)
            {
                return;
            }

            if (!isChanged)
            {
                continue;
            }

            fixed (byte* buffer = changes)
            {
                unsafe
                {
                    _ = ReadDescriptor(_changes, buffer, ChangeBufferSize);
                }
            }

            SetIsChanged();
        }
    }

    private static void CloseOnLinux()
    {
        if (_changes >= 0)
        {
            _ = CloseLinuxDescriptor(_changes);
            _changes = -1;
        }

        if (_stop >= 0)
        {
            _ = CloseLinuxDescriptor(_stop);
            _stop = -1;
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    private static safe partial long SystemCall(long call, long first);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    private static safe partial long SystemCall(
        long call,
        long first,
        long second);

    [LibraryImport(NativeLibraries.C, EntryPoint = "syscall")]
    private static safe partial long SystemCall(
        long call,
        long first,
        long second,
        long third);

    [LibraryImport(NativeLibraries.C, EntryPoint = "poll")]
    private static unsafe partial int Poll(
        PollDescriptor* descriptors,
        nuint count,
        int timeout);

    [LibraryImport(NativeLibraries.C, EntryPoint = "read")]
    private static unsafe partial nint ReadDescriptor(
        int descriptor,
        void* buffer,
        nuint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    private static unsafe partial nint WriteDescriptor(
        int descriptor,
        void* buffer,
        nuint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    private static safe partial int CloseLinuxDescriptor(int descriptor);
}
