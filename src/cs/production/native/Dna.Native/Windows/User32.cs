// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

[SupportedOSPlatform("windows")]
internal static partial class User32
{
    [LibraryImport(NativeLibraries.User32, EntryPoint = "RegisterClassExW")]
    public static unsafe partial ushort RegisterClass(Win32WindowClass* windowClass);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "UnregisterClassW")]
    public static unsafe partial int UnregisterClass(char* className, nint instance);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "CreateWindowExW")]
    public static unsafe partial nint CreateWindow(
        uint extendedStyle,
        char* className,
        char* title,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint parameter);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "DestroyWindow")]
    public static safe partial int DestroyWindow(nint window);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ShowWindow")]
    public static safe partial int ShowWindow(nint window, int command);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "DefWindowProcW")]
    public static safe partial nint CallDefaultProcedure(
        nint window,
        uint message,
        nint wParam,
        nint lParam);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "PeekMessageW")]
    public static unsafe partial int TryGetMessage(
        Win32Message* message,
        nint window,
        uint first,
        uint last,
        uint options);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetMessageW")]
    public static unsafe partial int WaitForMessage(
        Win32Message* message,
        nint window,
        uint first,
        uint last);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "TranslateMessage")]
    public static unsafe partial int TranslateMessage(Win32Message* message);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "DispatchMessageW")]
    public static unsafe partial nint DispatchMessage(Win32Message* message);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "OpenClipboard")]
    public static safe partial int OpenClipboard(nint window);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "CloseClipboard")]
    public static safe partial int CloseClipboard();

    [LibraryImport(NativeLibraries.User32, EntryPoint = "EmptyClipboard")]
    public static safe partial int EmptyClipboard();

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetClipboardData")]
    public static safe partial nint GetClipboardData(uint format);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetClipboardData")]
    public static safe partial nint SetClipboardData(uint format, nint memory);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "PostMessageW")]
    public static safe partial int PostMessage(
        nint window,
        uint message,
        nint wParam,
        nint lParam);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "LoadCursorW")]
    public static safe partial nint LoadCursor(nint instance, nint name);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetProcessDpiAwarenessContext")]
    public static safe partial int SetDpiAwareness(nint context);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetDpiForSystem")]
    public static safe partial uint GetSystemDpi();

    [LibraryImport(NativeLibraries.User32, EntryPoint = "AdjustWindowRectExForDpi")]
    public static unsafe partial int AddWindowFrame(
        Win32Rect* rect,
        uint style,
        int hasMenu,
        uint extendedStyle,
        uint dpi);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetSystemMetrics")]
    public static safe partial int GetSystemMetrics(int index);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetClientRect")]
    public static unsafe partial int GetClientRect(nint window, Win32Rect* rect);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetWindowPos")]
    public static safe partial int SetWindowPosition(
        nint window,
        nint insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetWindowPlacement")]
    public static unsafe partial int GetWindowPlacement(nint window, Win32WindowPlacement* placement);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetWindowPlacement")]
    public static unsafe partial int SetWindowPlacement(nint window, Win32WindowPlacement* placement);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetWindowLongPtrW")]
    public static safe partial nint GetWindowValue(nint window, int index);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetWindowLongPtrW")]
    public static safe partial nint SetWindowValue(
        nint window,
        int index,
        nint value);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "MonitorFromWindow")]
    public static safe partial nint GetMonitor(nint window, uint options);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetMonitorInfoW")]
    public static unsafe partial int GetMonitorInfo(nint monitor, Win32MonitorInfo* info);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "IsIconic")]
    public static safe partial int IsMinimized(nint window);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ValidateRect")]
    public static unsafe partial int MarkAsDrawn(nint window, Win32Rect* rect);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ClipCursor")]
    public static unsafe partial int KeepPointerInside(Win32Rect* area);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetCursorPos")]
    public static unsafe partial int GetPointerPosition(Win32Point* position);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetCursorPos")]
    public static safe partial int MovePointer(int x, int y);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ShowCursor")]
    public static safe partial int SetPointerShown(int isShown);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ClientToScreen")]
    public static unsafe partial int ConvertToScreen(nint window, Win32Point* position);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetFocus")]
    public static safe partial nint GetWindowWithFocus();

    [LibraryImport(NativeLibraries.User32, EntryPoint = "SetCapture")]
    public static safe partial nint CaptureMouse(nint window);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ReleaseCapture")]
    public static safe partial int ReleaseMouse();

    [LibraryImport(NativeLibraries.User32, EntryPoint = "MessageBoxW")]
    public static unsafe partial int ShowMessageBox(
        nint owner,
        char* text,
        char* title,
        uint options);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetKeyboardLayout")]
    public static safe partial nint GetKeyboardLayout(uint threadId);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "MapVirtualKeyExW")]
    public static safe partial uint ConvertKeyCode(
        uint code,
        uint conversion,
        nint layout);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "ToUnicodeEx")]
    public static unsafe partial int TranslateKey(
        uint virtualKey,
        uint scanCode,
        byte* keyStates,
        char* characters,
        int mostCharacters,
        uint options,
        nint layout);
}
