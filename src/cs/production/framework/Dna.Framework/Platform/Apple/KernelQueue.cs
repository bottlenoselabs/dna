// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class KernelQueue
{
    public const short UserFilter = -10;
    public const ushort AddFlag = 0x1;
    public const ushort ClearFlag = 0x20;
    public const uint TriggerNote = 0x01000000;

    public static QueueEvent CreateEvent(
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

    public static bool Change(int queue, Span<QueueEvent> changes)
    {
        fixed (QueueEvent* start = changes)
        {
            unsafe
            {
                return WaitForEvents(queue, start, changes.Length, null, 0, 0) >= 0;
            }
        }
    }

    public static bool WaitForEvent(int queue, out QueueEvent caught)
    {
        caught = default;
        fixed (QueueEvent* result = &caught)
        {
            unsafe
            {
                return WaitForEvents(queue, null, 0, result, 1, 0) >= 0;
            }
        }
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "kqueue")]
    public static safe partial int Create();

    [LibraryImport(NativeLibraries.C, EntryPoint = "kevent")]
    private static unsafe partial int WaitForEvents(
        int queue,
        QueueEvent* changes,
        int changeCount,
        QueueEvent* events,
        int eventCount,
        nint timeout);
}
