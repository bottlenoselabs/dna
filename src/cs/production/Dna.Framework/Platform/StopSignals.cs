// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class StopSignals
{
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
        if (OperatingSystem.IsMacOS())
        {
            var caught = InitializeOnMacOS();
            if (caught.IsError)
            {
                return caught.Error;
            }
        }
        else if (OperatingSystem.IsWindows())
        {
            var caught = InitializeOnWindows();
            if (caught.IsError)
            {
                return caught.Error;
            }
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

        if (OperatingSystem.IsMacOS())
        {
            ShutdownOnMacOS();
        }
        else if (OperatingSystem.IsWindows())
        {
            ShutdownOnWindows();
        }

        _isInitialized = false;
    }

    private static bool Request()
    {
        return Interlocked.Exchange(ref _isRequested, 1) == 0;
    }
}
