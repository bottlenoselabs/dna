// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Platform.Apple;

internal static unsafe class AppKit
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

    private static nint _application;
    private static nint _applicationDelegate;
    private static nint _windowDelegate;
    private static nint _runLoopMode;
    private static nint _distantPast;
    private static nint _window;
    private static nint _layer;
    private static bool _isQuitRequested;
    private static bool _isCloseRequested;
    private static bool _isResized;

    public static bool IsInitialized => _application != 0;

    public static bool IsQuitRequested => _isQuitRequested;

    public static bool IsCloseRequested => _isCloseRequested;

    public static Result Initialize()
    {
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
        ObjectiveC.PopAutoreleasePool(pool);
        return Result.Success;
    }

    public static void Shutdown()
    {
        ObjectiveC.SendVoid(_application, Selectors.SetDelegate, 0);
        Objects.Release(_distantPast);
        Objects.Release(_runLoopMode);
        Objects.Release(_windowDelegate);
        Objects.Release(_applicationDelegate);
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
        while (true)
        {
            var nextEvent = ObjectiveC.Send(_application, Selectors.NextEventMatchingMaskUntilDateInModeDequeue, AnyEvent, _distantPast, _runLoopMode, 1);
            if (nextEvent == 0)
            {
                break;
            }

            ObjectiveC.SendVoid(_application, Selectors.SendEvent, nextEvent);
        }

        ObjectiveC.SendVoid(_application, Selectors.UpdateWindows);
        if (_isResized)
        {
            _isResized = false;
            UpdateDrawableSize();
        }

        ObjectiveC.PopAutoreleasePool(pool);
    }

    public static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        if (_window != 0)
        {
            return new Error(ErrorCode.NotSupported, "DNA Graphics has one window for now."u8);
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var contentRectangle = new CGRect { Width = options.Width, Height = options.Height };
        var style = StyleTitled | StyleClosable | StyleMiniaturizable | StyleResizable;
        var allocated = ObjectiveC.Send(ObjectiveC.Class("NSWindow"u8), Selectors.Alloc);
        _window = ObjectiveC.Send(allocated, Selectors.InitWithContentRectStyleMaskBackingDefer, contentRectangle, style, BackingStoreBuffered, 0);
        ObjectiveC.SendVoid(_window, Selectors.SetReleasedWhenClosed, 0);
        var title = Objects.CreateString(options.Title);
        ObjectiveC.SendVoid(_window, Selectors.SetTitle, title);
        Objects.Release(title);
        ObjectiveC.SendVoid(_window, Selectors.SetTabbingMode, TabbingModeDisallowed);
        ObjectiveC.SendVoid(_window, Selectors.SetDelegate, _windowDelegate);
        _layer = Objects.Retain(ObjectiveC.Send(ObjectiveC.Class("CAMetalLayer"u8), Selectors.Layer));
        var contentView = ObjectiveC.Send(_window, Selectors.ContentView);
        ObjectiveC.SendVoid(contentView, Selectors.SetLayer, _layer);
        ObjectiveC.SendVoid(contentView, Selectors.SetWantsLayer, 1);
        UpdateDrawableSize();
        ObjectiveC.SendVoid(_window, Selectors.Center);
        ObjectiveC.SendVoid(_window, Selectors.MakeKeyAndOrderFront, 0);
        ObjectiveC.SendVoid(_application, Selectors.Activate);
        ObjectiveC.PopAutoreleasePool(pool);
        _isCloseRequested = false;
        return new Window(_window);
    }

    public static nint GetLayer(nint window)
    {
        return window != 0 && window == _window ? _layer : 0;
    }

    public static void DestroyWindow(nint window)
    {
        if (window == 0 || window != _window)
        {
            return;
        }

        ObjectiveC.SendVoid(_window, Selectors.SetDelegate, 0);
        ObjectiveC.SendVoid(_window, Selectors.Close);
        Objects.Release(_window);
        Objects.Release(_layer);
        _window = 0;
        _layer = 0;
    }

    private static void UpdateDrawableSize()
    {
        if (_window == 0)
        {
            return;
        }

        var contentView = ObjectiveC.Send(_window, Selectors.ContentView);
        var frame = ObjectiveC.SendRectangle(contentView, Selectors.Frame);
        var scale = ObjectiveC.SendDouble(_window, Selectors.BackingScaleFactor);
        ObjectiveC.SendVoid(_layer, Selectors.SetContentsScale, scale);
        ObjectiveC.SendVoid(_layer, Selectors.SetDrawableSize, new CGSize { Width = frame.Width * scale, Height = frame.Height * scale });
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
            ObjectiveC.RegisterClass(applicationDelegateClass);
        }

        var windowDelegateClass = ObjectiveC.Class("DnaWindowDelegate"u8);
        if (windowDelegateClass == 0)
        {
            windowDelegateClass = ObjectiveC.DefineClass(baseClass, "DnaWindowDelegate"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowShouldClose, (delegate* unmanaged<nint, nint, nint, byte>)&WindowShouldClose, "B@:@"u8);
            ObjectiveC.AddMethod(windowDelegateClass, Selectors.WindowDidResize, (delegate* unmanaged<nint, nint, nint, void>)&WindowDidResize, "v@:@"u8);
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
        _isQuitRequested = true;
        return TerminateCancel;
    }

    [UnmanagedCallersOnly]
    private static byte WindowShouldClose(
        nint instance,
        nint selector,
        nint sender)
    {
        _isCloseRequested = true;
        return 0;
    }

    [UnmanagedCallersOnly]
    private static void WindowDidResize(
        nint instance,
        nint selector,
        nint notification)
    {
        _isResized = true;
    }
}
