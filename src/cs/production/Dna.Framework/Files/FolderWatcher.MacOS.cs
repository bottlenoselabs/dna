// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class FolderWatcher
{
    private const int EventsOnlyFlag = 0x8000;
    private const short NodeFilter = -4;
    private const short UserFilter = -10;
    private const ushort AddFlag = 0x1;
    private const ushort ClearFlag = 0x20;
    private const uint WriteNote = 0x2;
    private const uint TriggerNote = 0x01000000;
    private const nuint StopEvent = 1;

    private static int _queue = -1;
    private static int _folder = -1;

    [SupportedOSPlatform("macos")]
    private static Result StartOnMacOS(ReadOnlySpan<byte> folder)
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        if (WriteTerminated(folder, path) < 0)
        {
            return new Error(ErrorCode.OutOfRange, "The folder to watch for changes has no path, or one that's too long."u8);
        }

        fixed (byte* pathBytes = path)
        {
            unsafe
            {
                _folder = OpenFolder(pathBytes, EventsOnlyFlag);
            }
        }

        _queue = _folder < 0 ? -1 : CreateQueue();
        if (_queue < 0)
        {
            CloseOnMacOS();
            return Error.Create(ErrorCode.NativeFunctionFailed, "The folder '{0}' couldn't be watched for changes."u8, folder);
        }

        Span<QueueEvent> changes = stackalloc QueueEvent[2];
        changes[0] = CreateEvent((nuint)_folder, NodeFilter, AddFlag | ClearFlag, WriteNote);
        changes[1] = CreateEvent(StopEvent, UserFilter, AddFlag | ClearFlag, 0);
        if (!ChangeQueue(changes))
        {
            CloseOnMacOS();
            return Error.Create(ErrorCode.NativeFunctionFailed, "A kqueue couldn't be told to watch the folder '{0}'."u8, folder);
        }

        return Result.Success;
    }

    [SupportedOSPlatform("macos")]
    private static void WakeOnMacOS()
    {
        Span<QueueEvent> changes = stackalloc QueueEvent[1];
        changes[0] = CreateEvent(StopEvent, UserFilter, 0, TriggerNote);
        _ = ChangeQueue(changes);
    }

    private static void WatchOnMacOS()
    {
        QueueEvent caught;
        while (true)
        {
            unsafe
            {
                if (WaitForEvents(_queue, null, 0, &caught, 1, 0) < 0 || caught.Filter == UserFilter)
                {
                    return;
                }
            }

            SetIsChanged();
        }
    }

    private static void CloseOnMacOS()
    {
        if (_queue >= 0)
        {
            _ = CloseDescriptor(_queue);
            _queue = -1;
        }

        if (_folder >= 0)
        {
            _ = CloseDescriptor(_folder);
            _folder = -1;
        }
    }

    private static QueueEvent CreateEvent(
        nuint identifier,
        short filter,
        ushort flags,
        uint filterFlags)
    {
        return new QueueEvent
        {
            Identifier = identifier,
            Filter = filter,
            Flags = flags,
            FilterFlags = filterFlags
        };
    }

    private static bool ChangeQueue(Span<QueueEvent> changes)
    {
        fixed (QueueEvent* start = changes)
        {
            unsafe
            {
                return WaitForEvents(_queue, start, changes.Length, null, 0, 0) >= 0;
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    private static unsafe partial int OpenFolder(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "kqueue")]
    private static safe partial int CreateQueue();

    [LibraryImport(NativeLibraries.C, EntryPoint = "kevent")]
    private static unsafe partial int WaitForEvents(
        int queue,
        QueueEvent* changes,
        int changeCount,
        QueueEvent* events,
        int eventCount,
        nint timeout);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    private static safe partial int CloseDescriptor(int descriptor);
}
