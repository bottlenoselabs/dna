// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppKit
{
    private const nint ActivationPolicyRegular = 0;
    private const nint TerminateCancel = 0;
    private const nint StyleTitled = 1;
    private const nint StyleClosable = 2;
    private const nint StyleMiniaturizable = 4;
    private const nint StyleResizable = 8;
    private const nint BackingStoreBuffered = 2;
    private const nint TabbingModeDisallowed = 2;
    private const nint AnyEvent = -1;
    private const nint OcclusionStateVisible = 2;
    private const nint ActivityUserInitiatedAllowingIdleSystemSleep = 0x00EFFFFF;
    private const nint ApplicationDefinedEvent = 15;

    private static nint _application;
    private static nint _applicationDelegate;
    private static nint _windowDelegate;
    private static nint _runLoopMode;
    private static nint _distantPast;
    private static nint _distantFuture;
    private static nint _activity;
    private static bool _isQuitRequested;
    private static bool _isGameDone;
    private static delegate*<void> _runGame;

    public static bool IsInitialized => _application != 0;

    public static bool IsQuitRequested => Volatile.Read(ref _isQuitRequested);

    public static Result Initialize()
    {
        if (TargetPlatform.IsMacOS && !Thread.IsMain)
        {
            return new Error(ErrorCode.NotSupported, "macOS only allows windows on the thread that the program starts on."u8);
        }

        if (!ObjectiveC.LoadFramework("/System/Library/Frameworks/AppKit.framework/AppKit"u8) ||
            !ObjectiveC.LoadFramework("/System/Library/Frameworks/QuartzCore.framework/QuartzCore"u8))
        {
            return new Error(ErrorCode.NativeLibraryMissing, "AppKit or QuartzCore couldn't be loaded."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        _application = ObjectiveC.Send(ObjectiveC.Class("NSApplication"u8), Selectors.SharedApplication);
        ObjectiveC.SendVoid(_application, Selectors.SetActivationPolicy, ActivationPolicyRegular);
        CreateMenus();
        CreateDelegates();
        ObjectiveC.SendVoid(_application, Selectors.SetDelegate, _applicationDelegate);
        ObjectiveC.SendVoid(_application, Selectors.FinishLaunching);
        _runLoopMode = Objects.CreateString("kCFRunLoopDefaultMode"u8);
        _distantPast = Objects.Retain(ObjectiveC.Send(ObjectiveC.Class("NSDate"u8), Selectors.DistantPast));
        _distantFuture = Objects.Retain(ObjectiveC.Send(ObjectiveC.Class("NSDate"u8), Selectors.DistantFuture));
        ObjectiveC.PopAutoreleasePool(pool);
        return Result.Success;
    }

    public static void Shutdown()
    {
        ObjectiveC.SendVoid(_application, Selectors.SetDelegate, 0);
        SetActivity(false);
        Objects.Release(_distantFuture);
        Objects.Release(_distantPast);
        Objects.Release(_runLoopMode);
        Objects.Release(_windowDelegate);
        Objects.Release(_applicationDelegate);
        _distantFuture = 0;
        _distantPast = 0;
        _runLoopMode = 0;
        _windowDelegate = 0;
        _applicationDelegate = 0;
        _application = 0;
        _isQuitRequested = false;
    }

    public static void PumpEvents()
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        while (HandleEvent(_distantPast))
        {
        }

        Display.WriteCopied();

        ObjectiveC.SendVoid(_application, Selectors.UpdateWindows);
        ObjectiveC.PopAutoreleasePool(pool);
    }

    public static bool RunGame(delegate*<void> run)
    {
        _runGame = run;
        _isGameDone = false;
        var thread = Thread.Start(&RunGameThread, ThreadWork.Frame);
        if (thread.IsError)
        {
            return false;
        }

        while (!Volatile.Read(ref _isGameDone))
        {
            var pool = ObjectiveC.PushAutoreleasePool();
            _ = HandleEvent(_distantFuture);
            Display.AddChange();
            Display.WriteCopied();
            ObjectiveC.SendVoid(_application, Selectors.UpdateWindows);
            ObjectiveC.PopAutoreleasePool(pool);
        }

        thread.Value.Join();
        return true;
    }

    public static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var contentRectangle = new CGRect
        {
            Width = options.Width,
            Height = options.Height
        };
        var style = StyleTitled | StyleClosable | StyleMiniaturizable | StyleResizable;
        var allocated = ObjectiveC.Send(ObjectiveC.Class("NSWindow"u8), Selectors.Alloc);
        var window = ObjectiveC.Send(allocated, Selectors.InitWithContentRectStyleMaskBackingDefer, contentRectangle, style, BackingStoreBuffered, 0);
        ObjectiveC.SendVoid(window, Selectors.SetReleasedWhenClosed, 0);
        var title = Objects.CreateString(options.Title);
        ObjectiveC.SendVoid(window, Selectors.SetTitle, title);
        Objects.Release(title);
        ObjectiveC.SendVoid(window, Selectors.SetTabbingMode, TabbingModeDisallowed);
        ObjectiveC.SendVoid(window, Selectors.SetDelegate, _windowDelegate);
        ObjectiveC.SendVoid(window, Selectors.SetAcceptsMouseMovedEvents, 1);
        var layer = Objects.Retain(ObjectiveC.Send(ObjectiveC.Class("CAMetalLayer"u8), Selectors.Layer));
        var contentView = AppleTextView.Create(contentRectangle);
        ObjectiveC.SendVoid(window, Selectors.SetContentView, contentView);
        Objects.Release(contentView);
        _ = ObjectiveC.SendByte(window, Selectors.MakeFirstResponder, contentView);
        ObjectiveC.SendVoid(contentView, Selectors.SetLayer, layer);
        ObjectiveC.SendVoid(contentView, Selectors.SetWantsLayer, 1);
        var state = new WindowState
        {
            Window = window,
            Layer = layer
        };
        var id = Display.Windows.Add(state);
        ObjectiveC.SendVoid(window, Selectors.Center);
        ObjectiveC.SendVoid(window, Selectors.MakeKeyAndOrderFront, 0);
        ObjectiveC.SendVoid(_application, Selectors.Activate);
        UpdateWindow(ref Display.Windows.Get(id));
        ObjectiveC.PopAutoreleasePool(pool);
        return new Window(id);
    }

    public static void SetActivity(bool isActive)
    {
        if (isActive && _activity == 0)
        {
            BeginActivity();
        }
        else if (!isActive && _activity != 0)
        {
            EndActivity();
        }
    }

    public static void DestroyWindow(Id<WindowState> id)
    {
        ref var state = ref Display.Windows.Get(id);
        ObjectiveC.SendVoid(state.Window, Selectors.SetDelegate, 0);
        ObjectiveC.SendVoid(state.Window, Selectors.Close);
        Objects.Release(state.Window);
        Objects.Release(state.Layer);
        _ = Display.Windows.Remove(id);
    }

    private static bool HandleEvent(nint untilDate)
    {
        var nextEvent = ObjectiveC.Send(_application, Selectors.NextEventMatchingMaskUntilDateInModeDequeue, AnyEvent, untilDate, _runLoopMode, 1);
        if (nextEvent == 0)
        {
            return false;
        }

        if (AppleInput.Handle(nextEvent))
        {
            ObjectiveC.SendVoid(_application, Selectors.SendEvent, nextEvent);
        }

        return true;
    }

    private static void RunGameThread()
    {
        unsafe
        {
            _runGame();
        }
        Volatile.Write(ref _isGameDone, true);
        WakeMainThread();
    }

    public static void WakeMainThread()
    {
        var wakeEvent = ObjectiveC.Send(
            ObjectiveC.Class("NSEvent"u8),
            Selectors.OtherEventWithType,
            ApplicationDefinedEvent,
            default,
            0,
            0,
            0,
            0,
            0,
            0,
            0);
        ObjectiveC.SendVoid(_application, Selectors.PostEventAtStart, wakeEvent, 0);
    }

    private static void UpdateWindows()
    {
        foreach (var entry in Display.Windows)
        {
            UpdateWindow(ref entry.Value);
        }

        Display.AddChange();
    }

    private static void UpdateWindow(ref WindowState state)
    {
        var occlusionState = ObjectiveC.Send(state.Window, Selectors.OcclusionState);
        Volatile.Write(ref state.IsVisible, (occlusionState & OcclusionStateVisible) != 0);
        var contentView = ObjectiveC.Send(state.Window, Selectors.ContentView);
        var frame = ObjectiveC.SendRectangle(contentView, Selectors.Frame);
        var scale = ObjectiveC.SendDouble(state.Window, Selectors.BackingScaleFactor);
        ObjectiveC.SendVoid(state.Layer, Selectors.SetContentsScale, scale);
        var width = Math.Max((int)(frame.Width * scale), 1);
        var height = Math.Max((int)(frame.Height * scale), 1);
        Volatile.Write(ref state.ChangedDrawableSize, ((long)width << 32) | (uint)height);
        var screen = ObjectiveC.Send(state.Window, Selectors.Screen);
        Volatile.Write(ref state.DisplayFrameRate, (int)ObjectiveC.Send(screen, Selectors.MaximumFramesPerSecond));
    }

    private static void BeginActivity()
    {
        var pool = ObjectiveC.PushAutoreleasePool();
        var processInfo = ObjectiveC.Send(ObjectiveC.Class("NSProcessInfo"u8), Selectors.ProcessInfo);
        var reason = Objects.CreateString("A game is running"u8);
        _activity = Objects.Retain(ObjectiveC.Send(processInfo, Selectors.BeginActivityWithOptionsReason, ActivityUserInitiatedAllowingIdleSystemSleep, reason));
        Objects.Release(reason);
        ObjectiveC.PopAutoreleasePool(pool);
    }

    private static void EndActivity()
    {
        var processInfo = ObjectiveC.Send(ObjectiveC.Class("NSProcessInfo"u8), Selectors.ProcessInfo);
        ObjectiveC.SendVoid(processInfo, Selectors.EndActivity, _activity);
        Objects.Release(_activity);
        _activity = 0;
    }

    private static void CreateMenus()
    {
        var mainMenu = Objects.New("NSMenu"u8);
        var applicationItem = Objects.New("NSMenuItem"u8);
        ObjectiveC.SendVoid(mainMenu, Selectors.AddItem, applicationItem);
        var applicationMenu = Objects.New("NSMenu"u8);
        var quitTitle = Objects.CreateString("Quit"u8);
        var quitKey = Objects.CreateString("q"u8);
        _ = ObjectiveC.Send(applicationMenu, Selectors.AddItemWithTitleActionKeyEquivalent, quitTitle, Selectors.Terminate, quitKey);
        ObjectiveC.SendVoid(applicationItem, Selectors.SetSubmenu, applicationMenu);
        ObjectiveC.SendVoid(_application, Selectors.SetMainMenu, mainMenu);
        Objects.Release(quitKey);
        Objects.Release(quitTitle);
        Objects.Release(applicationMenu);
        Objects.Release(applicationItem);
        Objects.Release(mainMenu);
    }

    private static void CreateDelegates()
    {
        var baseClass = ObjectiveC.Class("NSObject"u8);
        var applicationDelegateClass = ObjectiveC.Class("DnaApplicationDelegate"u8);
        if (applicationDelegateClass == 0)
        {
            applicationDelegateClass = ObjectiveC.DefineClass(baseClass, "DnaApplicationDelegate"u8);
            ObjectiveC.AddMethod(applicationDelegateClass, Selectors.ApplicationShouldTerminate, (delegate* unmanaged<nint, nint, nint, nint>)&ApplicationShouldTerminate, "Q@:@"u8);
            ObjectiveC.AddMethod(applicationDelegateClass, Selectors.ApplicationDidChangeScreenParameters, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidChange, "v@:@"u8);
            ObjectiveC.RegisterClass(applicationDelegateClass);
        }

        var windowDelegateClass = ObjectiveC.Class("DnaWindowDelegate"u8);
        if (windowDelegateClass == 0)
        {
            windowDelegateClass = ObjectiveC.DefineClass(baseClass, "DnaWindowDelegate"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowShouldClose, (delegate* unmanaged<nint, nint, nint, byte>)&WindowShouldClose, "B@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidResize, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidChange, "v@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidChangeOcclusionState, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidChange, "v@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidChangeBackingProperties, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidChange, "v@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidChangeScreen, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidChange, "v@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidResignKey, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidResignKey, "v@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidEndLiveResize, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidEndLiveResize, "v@:@"u8);
            ObjectiveC.RegisterClass(windowDelegateClass);
        }

        _applicationDelegate = ObjectiveC.Send(applicationDelegateClass, Selectors.New);
        _windowDelegate = ObjectiveC.Send(windowDelegateClass, Selectors.New);
    }

    [UnmanagedCallersOnly]
    private static nint ApplicationShouldTerminate(
        nint instance,
        nint selector,
        nint sender)
    {
        Volatile.Write(ref _isQuitRequested, true);
        Display.AddChange();
        return TerminateCancel;
    }

    [UnmanagedCallersOnly]
    private static byte WindowShouldClose(
        nint instance,
        nint selector,
        nint sender)
    {
        foreach (var entry in Display.Windows)
        {
            if (entry.Value.Window == sender)
            {
                Volatile.Write(ref entry.Value.IsCloseRequested, true);
            }
        }

        Display.AddChange();

        return 0;
    }

    [UnmanagedCallersOnly]
    private static void WindowDidChange(
        nint instance,
        nint selector,
        nint notification)
    {
        UpdateWindows();
    }

    [UnmanagedCallersOnly]
    private static void WindowDidResignKey(
        nint instance,
        nint selector,
        nint notification)
    {
        Input.ReleaseAll();
        Display.AddChange();
    }

    [UnmanagedCallersOnly]
    private static void WindowDidEndLiveResize(
        nint instance,
        nint selector,
        nint notification)
    {
        Input.ReleaseMouseButtons();
        Display.AddChange();
    }
}
