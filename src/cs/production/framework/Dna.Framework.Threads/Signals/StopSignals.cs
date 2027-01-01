// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class StopSignals
{
    private const int InterruptSignal = 2;
    private const int TerminateSignal = 15;
    private const nint DefaultAction = 0;

    private static int _isRequested;
    private static bool _isInitialized;

    public static bool IsRequested => Volatile.Read(ref _isRequested) != 0;

    public static Result Initialize()
    {
        if (_isInitialized)
        {
            Checks.Fail("The stop signals are already caught: shut them down before catching them again."u8);
            return Result.Success;
        }

        Volatile.Write(ref _isRequested, 0);
        if (TargetPlatform.IsMacOS)
        {
            var caught = InitializeOnMacOS();
            if (caught.IsError)
            {
                return caught.Error;
            }
        }
        else if (TargetPlatform.IsWindows)
        {
            var caught = InitializeOnWindows();
            if (caught.IsError)
            {
                return caught.Error;
            }
        }
        else if (TargetPlatform.IsLinux && TargetPlatform.IsZeroCSharp)
        {
            InitializeOnLinux();
        }

        _isInitialized = true;
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (TargetPlatform.IsMacOS)
        {
            ShutdownOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            ShutdownOnWindows();
        }
        else if (TargetPlatform.IsLinux && TargetPlatform.IsZeroCSharp)
        {
            ShutdownOnLinux();
        }

        _isInitialized = false;
    }

    private static bool Request()
    {
        return Interlocked.Exchange(ref _isRequested, 1) == 0;
    }
}
