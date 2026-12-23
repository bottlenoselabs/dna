// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class FolderWatcher
{
    private const uint FileNameChanges = 0x1;
    private const uint LastWriteChanges = 0x10;
    private const uint WaitForeverOnWindows = 0xFFFFFFFF;
    private const nint InvalidHandle = -1;

    private static nint _notification = InvalidHandle;
    private static nint _stopEvent;

    [SupportedOSPlatform("windows")]
    private static Result StartOnWindows(ReadOnlySpan<byte> folder)
    {
        Span<byte> joined = stackalloc byte[Files.MaximumPathLength];
        var joinedLength = folder.IsEmpty ? -1 : Files.Join(folder, default, true, joined);
        if (joinedLength < 0)
        {
            return new Error(ErrorCode.OutOfRange, "The folder to watch for changes has no path, or one that's too long."u8);
        }

        Span<char> path = stackalloc char[Files.MaximumPathLength + 1];
        var length = StringUtf16.Write(joined[..joinedLength], path, out _);
        path[length] = '\0';
        fixed (char* start = path)
        {
            unsafe
            {
                _notification = FindFirstChange(start, 0, FileNameChanges | LastWriteChanges);
            }
        }

        _stopEvent = _notification == InvalidHandle ? 0 : CreateStopEvent(0, 0, 0, 0);
        if (_stopEvent == 0)
        {
            CloseOnWindows();
            return Error.Create(ErrorCode.NativeFunctionFailed, "The folder '{0}' couldn't be watched for changes."u8, folder);
        }

        return Result.Success;
    }

    [SupportedOSPlatform("windows")]
    private static void WakeOnWindows()
    {
        _ = SetStopEvent(_stopEvent);
    }

    [SupportedOSPlatform("windows")]
    private static void WatchOnWindows()
    {
        Span<nint> handles = stackalloc nint[2];
        handles[0] = _notification;
        handles[1] = _stopEvent;
        while (true)
        {
            uint caught;
            fixed (nint* start = handles)
            {
                unsafe
                {
                    caught = WaitForObjects(2, start, 0, WaitForeverOnWindows);
                }
            }

            if (caught != 0)
            {
                return;
            }

            SetIsChanged();
            if (FindNextChange(_notification) == 0)
            {
                return;
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static void CloseOnWindows()
    {
        if (_notification != InvalidHandle)
        {
            _ = FindCloseChange(_notification);
            _notification = InvalidHandle;
        }

        if (_stopEvent != 0)
        {
            _ = Kernel32.CloseHandle(_stopEvent);
            _stopEvent = 0;
        }
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindFirstChangeNotificationW")]
    private static unsafe partial nint FindFirstChange(
        char* path,
        int isWatchingSubtree,
        uint filter);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindNextChangeNotification")]
    private static safe partial int FindNextChange(nint notification);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "FindCloseChangeNotification")]
    private static safe partial int FindCloseChange(nint notification);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "CreateEventW")]
    private static safe partial nint CreateStopEvent(
        nint attributes,
        int isManualReset,
        int isSignaled,
        nint name);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "SetEvent")]
    private static safe partial int SetStopEvent(nint stopEvent);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "WaitForMultipleObjects")]
    private static unsafe partial uint WaitForObjects(
        uint count,
        nint* handles,
        int isWaitingForAll,
        uint milliseconds);
}
