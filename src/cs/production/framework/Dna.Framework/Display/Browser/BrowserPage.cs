// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("browser")]
internal static partial class BrowserPage
{
    public static Result<Window> CreateWindow(scoped in WindowOptions options)
    {
        var id = Display.Windows.Add(default);
        if (id.IsNone)
        {
            return new Error(ErrorCode.OutOfRange, "There's no room for another window."u8);
        }

        fixed (byte* title = options.Title)
        {
            unsafe
            {
                OpenWindow(
                    title,
                    options.Title.Length,
                    options.Width,
                    options.Height);
            }
        }

        Update(ref Display.Windows.Get(id));
        return new Window(id);
    }

    public static void PumpEvents()
    {
        foreach (var entry in Display.Windows)
        {
            Update(ref entry.Value);
            BrowserInput.PumpEvents();
        }
    }

    public static void DestroyWindow(Id<WindowState> id)
    {
        _ = Display.Windows.Remove(id);
        CloseWindow();
    }

    private static void Update(ref WindowState state)
    {
        var size = TakeWindowSize();
        if (size != 0)
        {
            state.ChangedDrawableSize = size;
        }

        state.IsVisible = IsWindowVisible() != 0;
    }

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "openWindow")]
    private static unsafe partial void OpenWindow(
        byte* title,
        int titleLength,
        int width,
        int height);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "closeWindow")]
    private static safe partial void CloseWindow();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "takeWindowSize")]
    private static safe partial long TakeWindowSize();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "isWindowVisible")]
    private static safe partial int IsWindowVisible();
}
