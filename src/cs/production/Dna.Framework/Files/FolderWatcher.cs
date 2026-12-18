// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class FolderWatcher
{
    private static Thread _thread;
    private static int _isChanged;
    private static bool _isStarted;

    public static bool IsStarted => _isStarted;

    public static Result Start(ReadOnlySpan<byte> folder)
    {
        if (_isStarted)
        {
            Checks.Fail("A folder is already watched for changes."u8);
            return Result.Success;
        }

        Volatile.Write(ref _isChanged, 0);
        Result started;
        if (TargetSystem.IsMacOS)
        {
            started = StartOnMacOS(folder);
        }
        else if (TargetSystem.IsLinux)
        {
            started = StartOnLinux(folder);
        }
        else if (TargetSystem.IsWindows)
        {
            started = StartOnWindows(folder);
        }
        else
        {
            started = new Error(ErrorCode.NotSupported, "Folders can't be watched for changes on this operating system."u8);
        }

        if (started.IsError)
        {
            return Result.FromError(started.Error);
        }

        var thread = Thread.Start(&Watch);
        if (thread.IsError)
        {
            Close();
            return thread.Error;
        }

        _thread = thread.Value;
        _isStarted = true;
        return Result.Success;
    }

    public static bool TakeIsChanged()
    {
        return _isStarted && Interlocked.Exchange(ref _isChanged, 0) != 0;
    }

    public static void Stop()
    {
        if (!_isStarted)
        {
            return;
        }

        if (TargetSystem.IsMacOS)
        {
            WakeOnMacOS();
        }
        else if (TargetSystem.IsLinux)
        {
            WakeOnLinux();
        }
        else if (TargetSystem.IsWindows)
        {
            WakeOnWindows();
        }

        _thread.Join();
        _thread = default;
        Close();
        _isStarted = false;
    }

    private static void Watch()
    {
        if (TargetSystem.IsMacOS)
        {
            WatchOnMacOS();
        }
        else if (TargetSystem.IsLinux)
        {
            WatchOnLinux();
        }
        else if (TargetSystem.IsWindows)
        {
            WatchOnWindows();
        }
    }

    private static void SetIsChanged()
    {
        Volatile.Write(ref _isChanged, 1);
    }

    private static void Close()
    {
        if (TargetSystem.IsMacOS)
        {
            CloseOnMacOS();
        }
        else if (TargetSystem.IsLinux)
        {
            CloseOnLinux();
        }
        else if (TargetSystem.IsWindows)
        {
            CloseOnWindows();
        }
    }

    private static int WriteTerminated(ReadOnlySpan<byte> folder, Span<byte> destination)
    {
        if (folder.IsEmpty || folder.Length >= destination.Length || folder.Contains((byte)0))
        {
            return -1;
        }

        folder.CopyTo(destination);
        destination[folder.Length] = 0;
        return folder.Length;
    }
}
