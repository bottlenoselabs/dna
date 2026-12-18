// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Platform
{
    private const int MaximumWindowCount = 1;

    public static bool IsInitialized => Windows.IsAlive;

    internal static bool IsQuitRequested => TargetSystem.IsMacOS && AppKit.IsQuitRequested;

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

        if (!TargetSystem.IsMacOS && !TargetSystem.IsWindows)
        {
            return new Error(ErrorCode.NotSupported, "DNA can't open windows on Linux yet."u8);
        }

        Windows = ObjectPool.Create<WindowState>(Memory.Allocator, MaximumWindowCount);
        if (!Windows.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of windows."u8);
        }

        var result = TargetSystem.IsWindows ? Win32.Initialize() : TargetSystem.IsMacOS ? AppKit.Initialize() : Result.Success;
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

        if (TargetSystem.IsWindows)
        {
            Win32.Shutdown();
        }
        else if (TargetSystem.IsMacOS)
        {
            AppKit.Shutdown();
        }

        Windows.Destroy();
        Windows = default;
    }

    public static bool PumpEvents()
    {
        if (TargetSystem.IsWindows)
        {
            Win32.PumpEvents();
        }
        else if (TargetSystem.IsMacOS)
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

        if (TargetSystem.IsWindows)
        {
            return Win32.CreateWindow(options);
        }

        return TargetSystem.IsMacOS ? AppKit.CreateWindow(options) : new Error(ErrorCode.NotSupported, "DNA can't open windows on Linux yet."u8);
    }

    internal static void DestroyWindow(Id<WindowState> id)
    {
        if (TargetSystem.IsWindows)
        {
            Win32.DestroyWindow(id);
        }
        else if (TargetSystem.IsMacOS)
        {
            AppKit.DestroyWindow(id);
        }
    }

    internal static bool IsOnWindowThread()
    {
        return TargetSystem.IsWindows ? Win32.IsOnItsThread : !TargetSystem.IsMacOS || Thread.IsMain;
    }

    internal static bool RunGame(delegate*<void> run)
    {
        return TargetSystem.IsWindows ? Win32.RunGame(run) : TargetSystem.IsMacOS && AppKit.RunGame(run);
    }

    internal static void SetRunningWhileHidden(bool isRunning)
    {
        if (TargetSystem.IsWindows)
        {
            Win32.SetPowerThrottling(!isRunning);
        }
        else if (TargetSystem.IsMacOS)
        {
            AppKit.SetActivity(isRunning);
        }
    }
}
