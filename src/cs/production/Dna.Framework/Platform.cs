// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Platform
{
    public static bool IsInitialized => AppKit.IsInitialized;

    internal static bool IsQuitRequested => AppKit.IsQuitRequested;

    public static Result Initialize()
    {
        if (IsInitialized)
        {
            return new Error(ErrorCode.NotSupported, "The platform is already initialized."u8);
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the platform."u8);
        }

        if (!OperatingSystem.IsMacOS())
        {
            return new Error(ErrorCode.NotSupported, "DNA only runs on macOS for now."u8);
        }

        var input = Input.Initialize();
        if (input.IsError)
        {
            return input.Error;
        }

        var appKit = AppKit.Initialize();
        if (appKit.IsError)
        {
            Input.Shutdown();
            return appKit.Error;
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        if (IsInitialized)
        {
            AppKit.Shutdown();
        }

        Input.Shutdown();
    }

    public static bool PumpEvents()
    {
        AppKit.PumpEvents();
        return !IsQuitRequested;
    }

    internal static bool RunGame(delegate*<void> run)
    {
        return AppKit.RunGame(run);
    }

    internal static void SetRunningWhileHidden(bool isRunning)
    {
        AppKit.SetActivity(isRunning);
    }
}
