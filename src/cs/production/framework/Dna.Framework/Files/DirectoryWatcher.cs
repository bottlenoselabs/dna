// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class DirectoryWatcher
{
    private static Thread _thread;
    private static int _isChanged;
    private static bool _isStarted;

    public static bool IsStarted => _isStarted;

    public static Result Start(ReadOnlySpan<byte> directory)
    {
        if (_isStarted)
        {
            Checks.Fail("A folder is already watched for changes."u8);
            return Result.Success;
        }

        Volatile.Write(ref _isChanged, 0);
        Result started;
        if (TargetPlatform.IsMacOS)
        {
            started = StartOnMacOS(directory);
        }
        else if (TargetPlatform.IsLinux)
        {
            started = StartOnLinux(directory);
        }
        else if (TargetPlatform.IsWindows)
        {
            started = StartOnWindows(directory);
        }
        else
        {
            started = new Error(ErrorCode.NotSupported, "Folders can't be watched for changes on this operating system."u8);
        }

        if (started.IsError)
        {
            return Result.FromError(started.Error);
        }

        var thread = Thread.Start(&Watch, ThreadWork.Background);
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

        if (TargetPlatform.IsMacOS)
        {
            WakeOnMacOS();
        }
        else if (TargetPlatform.IsLinux)
        {
            WakeOnLinux();
        }
        else if (TargetPlatform.IsWindows)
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
        if (TargetPlatform.IsMacOS)
        {
            WatchOnMacOS();
        }
        else if (TargetPlatform.IsLinux)
        {
            WatchOnLinux();
        }
        else if (TargetPlatform.IsWindows)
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
        if (TargetPlatform.IsMacOS)
        {
            CloseOnMacOS();
        }
        else if (TargetPlatform.IsLinux)
        {
            CloseOnLinux();
        }
        else if (TargetPlatform.IsWindows)
        {
            CloseOnWindows();
        }
    }

    private static int WriteTerminated(ReadOnlySpan<byte> directory, Span<byte> destination)
    {
        if (directory.IsEmpty || directory.Length >= destination.Length || directory.Contains((byte)0))
        {
            return -1;
        }

        directory.CopyTo(destination);
        destination[directory.Length] = 0;
        return directory.Length;
    }
}
