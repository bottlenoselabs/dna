// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Display
{
    private const int MaximumWindowCount = 1;

    public static bool IsInitialized => Windows.IsAlive;

    public static Window Window { get; private set; }

    internal static bool IsQuitRequested => TargetPlatform.IsMacOS && AppKit.IsQuitRequested;

    internal static PoolBounded<WindowState> Windows { get; private set; }

    public static Result Initialize(scoped in WindowOptions options)
    {
        if (IsInitialized)
        {
            return new Error(ErrorCode.NotSupported, "The display is already initialized."u8);
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the display."u8);
        }

        if (!Input.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the input before the display."u8);
        }

        if (TargetPlatform.IsLinux)
        {
            return CreateNoWindowsError();
        }

        Windows = PoolBounded.Create<WindowState>(Memory.Allocator, MaximumWindowCount);
        if (!Windows.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of windows."u8);
        }

        var result = TargetPlatform.IsWindows ? Win32.Initialize() : TargetPlatform.IsMacOS ? AppKit.Initialize() : Result.Success;
        if (result.IsError)
        {
            Windows.Destroy();
            Windows = default;
            return Result.FromError(result.Error);
        }

        Copied.IsCopied = false;
        var window = CreateWindow(options);
        if (window.IsError)
        {
            Shutdown();
            return window.Error;
        }

        Window = window.Value;
        return Result.Success;
    }

    public static void Shutdown()
    {
        Settings = default;
        if (!IsInitialized)
        {
            return;
        }

        if (!IsOnWindowThread())
        {
            Checks.Fail("The display was shut down on another thread than the one that initialized it."u8);
            return;
        }

        foreach (var entry in Windows)
        {
            DestroyWindow(entry.Handle);
        }

        Window = default;
        if (TargetPlatform.IsWindows)
        {
            Win32.Shutdown();
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.Shutdown();
        }

        Windows.Destroy();
        Windows = default;
    }

    public static bool PumpEvents()
    {
        if (TargetPlatform.IsWindows)
        {
            Win32.PumpEvents();
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.PumpEvents();
        }
        else if (TargetPlatform.IsBrowser)
        {
            BrowserPage.PumpEvents();
        }

        return !IsQuitRequested;
    }

    internal static void WaitForRefreshes(in FramePacing pacing, long lastFrameTimestamp)
    {
        if (TargetPlatform.IsWindows)
        {
            WindowsRefreshes.Wait(pacing, lastFrameTimestamp);
        }
    }

    internal static int ReadFrameRate()
    {
        return TargetPlatform.IsWindows ? WindowsRefreshes.ReadFrameRate() : Window.DisplayFrameRate;
    }

    private static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        if (TargetPlatform.IsWindows)
        {
            return Win32.CreateWindow(options);
        }

        if (TargetPlatform.IsBrowser)
        {
            return BrowserPage.CreateWindow(options);
        }

        return TargetPlatform.IsMacOS ? AppKit.CreateWindow(options) : CreateNoWindowsError();
    }

    private static Error CreateNoWindowsError()
    {
        return new Error(ErrorCode.NotSupported, "DNA can't open windows on Linux yet."u8);
    }

    private static void DestroyWindow(Handle<WindowState> handle)
    {
        if (TargetPlatform.IsWindows)
        {
            Win32.DestroyWindow(handle);
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.DestroyWindow(handle);
        }
        else if (TargetPlatform.IsBrowser)
        {
            BrowserPage.DestroyWindow(handle);
        }
    }

    private static bool IsOnWindowThread()
    {
        return TargetPlatform.IsWindows ? Win32.IsOnItsThread : !TargetPlatform.IsMacOS || Thread.IsMain;
    }

    internal static bool RunApp(delegate*<void> run)
    {
        if (TargetPlatform.IsBrowser)
        {
            unsafe
            {
                run();
            }

            return true;
        }

        return TargetPlatform.IsWindows ? Win32.RunApp(run) : TargetPlatform.IsMacOS && AppKit.RunApp(run);
    }

    internal static void SetRunningWhileHidden(bool isRunning)
    {
        if (TargetPlatform.IsWindows)
        {
            Win32.SetPowerThrottling(!isRunning);
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.SetActivity(isRunning);
        }
    }
}
