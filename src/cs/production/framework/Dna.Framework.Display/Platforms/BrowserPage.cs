// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("browser")]
internal static class BrowserPage
{
    public static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        var handle = Display.Windows.Add(default);
        if (handle.IsNone)
        {
            return new Error(ErrorCode.OutOfRange, "There's no room for another window."u8);
        }

        fixed (byte* title = options.Title.AsUtf8())
        {
            unsafe
            {
                Browser.OpenWindow(
                    title,
                    options.Title.Length,
                    options.Width,
                    options.Height);
            }
        }

        Input.IsBrowserOnMac = Browser.IsOnMac() != 0;
        Update(ref Display.Windows.Get(handle));
        return new Window(handle);
    }

    public static void PumpEvents()
    {
        foreach (var entry in Display.Windows)
        {
            Update(ref entry.Value);
            BrowserInput.PumpEvents();
        }
    }

    public static void DestroyWindow(Handle<WindowState> handle)
    {
        _ = Display.Windows.Remove(handle);
        BrowserGamepads.Shutdown();
        Browser.CloseWindow();
    }

    private static void Update(ref WindowState state)
    {
        var size = Browser.TakeWindowSize();
        if (size != 0)
        {
            state.SizeInPixels = size;
        }

        state.IsVisible = Browser.IsWindowVisible() != 0;
        state.IsFocused = Browser.IsWindowFocused() != 0;
    }
}
