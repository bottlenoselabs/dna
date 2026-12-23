// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class DirectoryWatcher
{
    private const int EventsOnlyFlag = 0x8000;
    private const short NodeFilter = -4;
    private const uint WriteNote = 0x2;
    private const nuint StopEvent = 1;

    private static int _queue = -1;
    private static int _directory = -1;

    [SupportedOSPlatform("macos")]
    private static Result StartOnMacOS(ReadOnlySpan<byte> directory)
    {
        Span<byte> path = stackalloc byte[Files.MaximumPathLength + 1];
        if (WriteTerminated(directory, path) < 0)
        {
            return new Error(ErrorCode.OutOfRange, "The folder to watch for changes has no path, or one that's too long."u8);
        }

        fixed (byte* pathBytes = path)
        {
            unsafe
            {
                _directory = Unix.OpenFile(pathBytes, EventsOnlyFlag);
            }
        }

        _queue = _directory < 0 ? -1 : KernelQueue.Create();
        if (_queue < 0)
        {
            CloseOnMacOS();
            return Error.Create(ErrorCode.NativeFunctionFailed, "The folder '{0}' couldn't be watched for changes."u8, directory);
        }

        Span<QueueEvent> changes = stackalloc QueueEvent[2];
        changes[0] = KernelQueue.CreateEvent((nuint)_directory, NodeFilter, KernelQueue.AddFlag | KernelQueue.ClearFlag, WriteNote);
        changes[1] = KernelQueue.CreateEvent(StopEvent, KernelQueue.UserFilter, KernelQueue.AddFlag | KernelQueue.ClearFlag, 0);
        if (!KernelQueue.Change(_queue, changes))
        {
            CloseOnMacOS();
            return Error.Create(ErrorCode.NativeFunctionFailed, "A kqueue couldn't be told to watch the folder '{0}'."u8, directory);
        }

        return Result.Success;
    }

    [SupportedOSPlatform("macos")]
    private static void WakeOnMacOS()
    {
        Span<QueueEvent> changes = stackalloc QueueEvent[1];
        changes[0] = KernelQueue.CreateEvent(StopEvent, KernelQueue.UserFilter, 0, KernelQueue.TriggerNote);
        _ = KernelQueue.Change(_queue, changes);
    }

    [SupportedOSPlatform("macos")]
    private static void WatchOnMacOS()
    {
        while (true)
        {
            if (!KernelQueue.WaitForEvent(_queue, out var caught) || caught.Filter == KernelQueue.UserFilter)
            {
                return;
            }

            SetIsChanged();
        }
    }

    [SupportedOSPlatform("macos")]
    private static void CloseOnMacOS()
    {
        if (_queue >= 0)
        {
            _ = Unix.CloseDescriptor(_queue);
            _queue = -1;
        }

        if (_directory >= 0)
        {
            _ = Unix.CloseDescriptor(_directory);
            _directory = -1;
        }
    }
}
