// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class Win32
{
    private const uint OverlappedWindowStyle = 0x00CF0000;
    private const uint AppWindowStyle = 0x00040000;
    private const uint RedrawOnResizeClassStyle = 0x0001 | 0x0002;
    private const int ShowDefault = 10;
    private const nint ArrowCursor = 32512;
    private const nint PerMonitorAwareV2 = -4;
    private const uint RemoveMessage = 1;
    private const int DefaultDpi = 96;
    private const int ScreenWidthMetric = 0;
    private const int ScreenHeightMetric = 1;
    private const uint NoZOrderFlag = 0x0004;
    private const uint NoActivateFlag = 0x0010;
    private const uint NoSizeFlag = 0x0001;
    private const uint NoMoveFlag = 0x0002;
    private const uint FrameChangedFlag = 0x0020;
    private const uint NoOwnerZOrderFlag = 0x0200;
    private const int StyleIndex = -16;
    private const uint NearestMonitor = 2;
    private const int MaximumTitleLength = 255;
    private const int MaximumClassNameLength = 15;
    private const int ProcessPowerThrottling = 4;
    private const uint PowerThrottlingVersion = 1;
    private const uint ExecutionSpeedThrottling = 1;

    private const uint NullMessage = 0x0000;
    private const uint SizeMessage = 0x0005;
    private const uint SetFocusMessage = 0x0007;
    private const uint KillFocusMessage = 0x0008;
    private const uint CloseMessage = 0x0010;
    private const uint PaintMessage = 0x000F;
    private const uint EraseBackgroundMessage = 0x0014;
    private const uint MouseActivateMessage = 0x0021;
    private const uint SystemCommandMessage = 0x0112;
    private const uint ExitSizeMoveMessage = 0x0232;
    private const uint DpiChangedMessage = 0x02E0;
    private const uint DisplayChangedMessage = 0x007E;
    private const uint SystemKeyDownMessage = 0x0104;
    private const nint KeyMenuCommand = 0xF100;
    private const nint SystemCommandMask = 0xFFF0;
    private const nint ClientArea = 1;
    private const nint ActivateAndEat = 2;

    private static nint _instance;
    private static ushort _windowClass;
    private static uint _threadId;
    private static nint _wakeWindow;
    private static bool _isGameDone;
    private static delegate*<void> _runApp;

    public static bool IsInitialized => _windowClass != 0;

    public static bool IsOnItsThread => IsInitialized && Kernel32.GetCurrentThreadId() == _threadId;

    public static Result Initialize()
    {
        _ = User32.SetDpiAwareness(PerMonitorAwareV2);
        unsafe
        {
            _instance = Kernel32.GetModuleHandle(null);
        }

        Span<char> className = stackalloc char[MaximumClassNameLength + 1];
        WriteText("DnaWindow"u8, className);
        fixed (char* classNamePointer = className)
        {
            var windowClass = new Win32WindowClass
            {
                Size = (uint)sizeof(Win32WindowClass),
                Style = RedrawOnResizeClassStyle,
                WindowProcedure = &HandleMessage,
                Instance = _instance,
                Cursor = User32.LoadCursor(0, ArrowCursor),
                ClassName = classNamePointer
            };
            unsafe
            {
                _windowClass = User32.RegisterClass(&windowClass);
            }
        }

        if (_windowClass == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Windows couldn't register DNA's class of windows."u8);
        }

        _threadId = Kernel32.GetCurrentThreadId();
        WindowsRefreshes.Initialize();
        WindowsGamepads.Initialize();
        WindowsKeyboardLayout.Update();
        return Result.Success;
    }

    public static void Shutdown()
    {
        WindowsMouse.Release();
        WindowsGamepads.Shutdown();
        WindowsKeyboardLayout.Shutdown();
        SetPowerThrottling(true);
        unsafe
        {
            _ = User32.UnregisterClass((char*)(nint)_windowClass, _instance);
        }

        _windowClass = 0;
        _instance = 0;
        _threadId = 0;
        _wakeWindow = 0;
    }

    public static void PumpEvents()
    {
        Win32Message message;
        unsafe
        {
            while (User32.TryGetMessage(&message, 0, 0, 0, RemoveMessage) != 0)
            {
                TranslateWhileTextIsWanted(&message);
                _ = User32.DispatchMessage(&message);
                WindowsKeyboardLayout.Update();
            }
        }

        Display.MakeChanges();
    }

    public static bool RunApp(delegate*<void> run)
    {
        _runApp = run;
        _isGameDone = false;
        var thread = Thread.Start(&RunAppThread, ThreadWork.Frame);
        if (thread.IsError)
        {
            return false;
        }

        Win32Message message;
        while (!Volatile.Read(ref _isGameDone))
        {
            unsafe
            {
                if (User32.WaitForMessage(&message, 0, 0, 0) <= 0)
                {
                    break;
                }

                TranslateWhileTextIsWanted(&message);
                _ = User32.DispatchMessage(&message);
                WindowsKeyboardLayout.Update();
            }

            Display.MakeChanges();
        }

        thread.Value.Join();
        return true;
    }

    public static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        var style = OverlappedWindowStyle;
        var extendedStyle = AppWindowStyle;
        var dpi = User32.GetSystemDpi();
        var rect = new Win32Rect
        {
            Right = ScaleToDpi(options.Width, dpi),
            Bottom = ScaleToDpi(options.Height, dpi)
        };
        unsafe
        {
            _ = User32.AddWindowFrame(&rect, style, 0, extendedStyle, dpi);
        }

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var x = Math.Max((User32.GetSystemMetrics(ScreenWidthMetric) - width) / 2, 0);
        var y = Math.Max((User32.GetSystemMetrics(ScreenHeightMetric) - height) / 2, 0);
        Span<char> title = stackalloc char[MaximumTitleLength + 1];
        WriteText(options.Title.AsUtf8(), title);
        nint window;
        fixed (char* titlePointer = title)
        {
            unsafe
            {
                window = User32.CreateWindow(
                    extendedStyle,
                    (char*)(nint)_windowClass,
                    titlePointer,
                    style,
                    x,
                    y,
                    width,
                    height,
                    0,
                    0,
                    _instance,
                    0);
            }
        }

        if (window == 0)
        {
            return new Error(ErrorCode.NativeFunctionFailed, "Windows couldn't make a window."u8);
        }

        var state = new WindowState
        {
            Window = window
        };
        var handle = Display.Windows.Add(state);
        _wakeWindow = window;
        _ = User32.ShowWindow(window, ShowDefault);
        UpdateWindow(ref Display.Windows.Get(handle));
        return new Window(handle);
    }

    public static void DestroyWindow(Handle<WindowState> handle)
    {
        ref var state = ref Display.Windows.Get(handle);
        var window = state.Window;
        _ = Display.Windows.Remove(handle);
        if (_wakeWindow == window)
        {
            _wakeWindow = 0;
        }

        _ = User32.DestroyWindow(window);
    }

    public static void SetFullScreen(ref WindowState state, bool isFullScreen)
    {
        var window = state.Window;
        var style = User32.GetWindowValue(window, StyleIndex);
        Volatile.Write(ref state.IsFullScreen, isFullScreen);
        if (isFullScreen)
        {
            state.PlacementBeforeFullScreen.SizeBytes = (uint)sizeof(Win32WindowPlacement);
            fixed (Win32WindowPlacement* placement = &state.PlacementBeforeFullScreen)
            {
                unsafe
                {
                    _ = User32.GetWindowPlacement(window, placement);
                }
            }

            _ = User32.SetWindowValue(window, StyleIndex, style & ~(nint)OverlappedWindowStyle);
            CoverMonitor(window, 0);
            return;
        }

        _ = User32.SetWindowValue(window, StyleIndex, style | (nint)OverlappedWindowStyle);
        fixed (Win32WindowPlacement* placement = &state.PlacementBeforeFullScreen)
        {
            unsafe
            {
                _ = User32.SetWindowPlacement(window, placement);
            }
        }

        _ = User32.SetWindowPosition(
            window,
            0,
            0,
            0,
            0,
            0,
            NoMoveFlag | NoSizeFlag | NoZOrderFlag | NoOwnerZOrderFlag | FrameChangedFlag);
    }

    public static void SetPowerThrottling(bool isAllowed)
    {
        var throttling = new Win32PowerThrottlingState
        {
            Version = PowerThrottlingVersion,
            ControlMask = isAllowed ? 0 : ExecutionSpeedThrottling
        };
        unsafe
        {
            _ = Kernel32.SetProcessInformation(Kernel32.GetCurrentProcess(), ProcessPowerThrottling, &throttling, (uint)sizeof(Win32PowerThrottlingState));
        }
    }

    public static void WakeWindowThread()
    {
        _ = User32.PostMessage(_wakeWindow, NullMessage, 0, 0);
    }

    public static void WriteClipboard(ReadOnlySpan<byte> utf8)
    {
        WindowsClipboard.Write(_wakeWindow, utf8);
    }

    private static unsafe void TranslateWhileTextIsWanted(Win32Message* message)
    {
        if (Input.IsTextWanted)
        {
            unsafe
            {
                _ = User32.TranslateMessage(message);
            }
        }
    }

    private static int ScaleToDpi(int size, uint dpi)
    {
        return (int)(((long)size * dpi) / DefaultDpi);
    }

    private static void WriteText(ReadOnlySpan<byte> utf8, Span<char> destination)
    {
        var length = Utf16.Write(utf8, destination[..^1], out _);
        destination[length] = '\0';
    }

    private static void RunAppThread()
    {
        unsafe
        {
            _runApp();
        }
        Volatile.Write(ref _isGameDone, true);
        _ = User32.PostMessage(_wakeWindow, NullMessage, 0, 0);
    }

    private static bool FindWindow(nint window, out Handle<WindowState> handle)
    {
        handle = default;
        if (!Display.Windows.IsAlive)
        {
            return false;
        }

        foreach (var entry in Display.Windows)
        {
            if (entry.Value.Window == window)
            {
                handle = entry.Handle;
                return true;
            }
        }

        return false;
    }

    private static void UpdateWindow(ref WindowState state)
    {
        var rect = default(Win32Rect);
        unsafe
        {
            _ = User32.GetClientRect(state.Window, &rect);
        }

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var isVisible = User32.IsMinimized(state.Window) == 0 && width > 0 && height > 0;
        Volatile.Write(ref state.IsVisible, isVisible);
        Volatile.Write(ref state.SizeInPixels, ((long)Math.Max(width, 1) << 32) | (uint)Math.Max(height, 1));
    }

    private static void KeepMonitorCovered(in WindowState state)
    {
        if (state.IsFullScreen && User32.IsMinimized(state.Window) == 0)
        {
            CoverMonitor(state.Window, NoZOrderFlag | NoActivateFlag);
        }
    }

    private static void CoverMonitor(nint window, uint flags)
    {
        var info = new Win32MonitorInfo { SizeBytes = (uint)sizeof(Win32MonitorInfo) };
        unsafe
        {
            _ = User32.GetMonitorInfo(User32.GetMonitor(window, NearestMonitor), &info);
        }

        var monitor = info.Monitor;
        _ = User32.SetWindowPosition(
            window,
            0,
            monitor.Left,
            monitor.Top,
            monitor.Right - monitor.Left,
            monitor.Bottom - monitor.Top,
            flags | NoOwnerZOrderFlag | FrameChangedFlag);
    }

    private static void MoveToSuggestedRect(nint window, nint suggested)
    {
        Win32Rect rect;
        unsafe
        {
            rect = *(Win32Rect*)suggested;
        }

        _ = User32.SetWindowPosition(
            window,
            0,
            rect.Left,
            rect.Top,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top,
            NoZOrderFlag | NoActivateFlag);
    }

    [UnmanagedCallersOnly]
    private static nint HandleMessage(
        nint window,
        uint message,
        nint wParam,
        nint lParam)
    {
        if (!FindWindow(window, out var handle))
        {
            return User32.CallDefaultProcedure(window, message, wParam, lParam);
        }

        if (WindowsInput.Handle(window, message, wParam, lParam, out var result))
        {
            return result;
        }

        switch (message)
        {
            case CloseMessage:
                Volatile.Write(ref Display.Windows.Get(handle).IsCloseRequested, true);
                return 0;
            case SizeMessage:
                KeepMonitorCovered(Display.Windows.Get(handle));
                UpdateWindow(ref Display.Windows.Get(handle));
                return 0;
            case DpiChangedMessage or DisplayChangedMessage when Display.Windows.Get(handle).IsFullScreen:
                KeepMonitorCovered(Display.Windows.Get(handle));
                return 0;
            case SystemKeyDownMessage when WindowsInput.IsFullScreenShortcut(wParam, lParam):
                if (!WindowsInput.IsRepeated(lParam) && !Display.Settings.IsReplaying)
                {
                    Display.IsFullScreen = !Display.IsFullScreen;
                }

                return 0;
            case DpiChangedMessage:
                MoveToSuggestedRect(window, lParam);
                return 0;
            case SetFocusMessage:
                Volatile.Write(ref Display.Windows.Get(handle).IsFocused, true);
                return 0;
            case KillFocusMessage:
                Volatile.Write(ref Display.Windows.Get(handle).IsFocused, false);
                WindowsMouse.Release();
                Input.ReleaseKeysAndMouseButtons();
                WindowsInput.ForgetMousePosition();
                return 0;
            case ExitSizeMoveMessage:
                Input.ReleaseMouseButtons();
                return 0;
            case PaintMessage:
                unsafe
                {
                    _ = User32.MarkAsDrawn(window, null);
                }

                return 0;
            case EraseBackgroundMessage:
                return 1;
            case MouseActivateMessage when (lParam & 0xFFFF) == ClientArea:
                return ActivateAndEat;
            case SystemCommandMessage when (wParam & SystemCommandMask) == KeyMenuCommand:
                return 0;
            default:
                return User32.CallDefaultProcedure(window, message, wParam, lParam);
        }
    }
}
