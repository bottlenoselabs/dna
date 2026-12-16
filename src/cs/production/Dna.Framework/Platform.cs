// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Platform
{
    private const int MaximumWindowCount = 1;

    public static bool IsInitialized => Windows.IsAlive;

    internal static bool IsQuitRequested => OperatingSystem.IsMacOS() && AppKit.IsQuitRequested;

    internal static ObjectPool<WindowState> Windows { get; private set; }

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

        if (!Input.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the input before the platform."u8);
        }

        if (!OperatingSystem.IsMacOS() && !OperatingSystem.IsWindows())
        {
            return new Error(ErrorCode.NotSupported, "DNA can't open windows on Linux yet."u8);
        }

        Windows = ObjectPool.Create<WindowState>(Memory.Allocator, MaximumWindowCount);
        if (!Windows.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of windows."u8);
        }

        var result = OperatingSystem.IsWindows() ? Win32.Initialize() : AppKit.Initialize();
        if (!result.IsError)
        {
            return Result.Success;
        }

        Windows.Destroy();
        Windows = default;
        return Result.FromError(result.Error);
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        foreach (var entry in Windows)
        {
            DestroyWindow(entry.Id);
        }

        if (OperatingSystem.IsWindows())
        {
            Win32.Shutdown();
        }
        else
        {
            AppKit.Shutdown();
        }

        Windows.Destroy();
        Windows = default;
    }

    public static bool PumpEvents()
    {
        if (OperatingSystem.IsWindows())
        {
            Win32.PumpEvents();
        }
        else
        {
            AppKit.PumpEvents();
        }

        return !IsQuitRequested;
    }

    internal static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        if (Windows.Count == Windows.Capacity)
        {
            return new Error(ErrorCode.NotSupported, "DNA has one window for now."u8);
        }

        return OperatingSystem.IsWindows() ? Win32.CreateWindow(options) : AppKit.CreateWindow(options);
    }

    internal static void DestroyWindow(Id<WindowState> id)
    {
        if (OperatingSystem.IsWindows())
        {
            Win32.DestroyWindow(id);
        }
        else
        {
            AppKit.DestroyWindow(id);
        }
    }

    internal static bool IsOnWindowThread()
    {
        return OperatingSystem.IsWindows() ? Win32.IsOnItsThread : !OperatingSystem.IsMacOS() || Thread.IsMain;
    }

    internal static bool RunGame(delegate*<void> run)
    {
        return OperatingSystem.IsWindows() ? Win32.RunGame(run) : AppKit.RunGame(run);
    }

    internal static void SetRunningWhileHidden(bool isRunning)
    {
        if (OperatingSystem.IsWindows())
        {
            Win32.SetPowerThrottling(!isRunning);
        }
        else
        {
            AppKit.SetActivity(isRunning);
        }
    }
}
