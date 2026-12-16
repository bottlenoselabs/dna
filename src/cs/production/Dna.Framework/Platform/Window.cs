// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Window
{
    private readonly Handle<WindowState> _handle;

    internal Window(Handle<WindowState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => AppKit.Windows.IsAlive && AppKit.Windows.Contains(_handle);

    public bool IsCloseRequested => Volatile.Read(ref State.IsCloseRequested);

    public bool IsVisible => Volatile.Read(ref State.IsVisible);

    internal nint Layer => State.Layer;

    private ref WindowState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A Window was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<WindowState>();
            }

            return ref AppKit.Windows.Get(_handle);
        }
    }

    public static Result<Window> Create(scoped in WindowOptions options)
    {
        return AppKit.IsInitialized
            ? AppKit.CreateWindow(options)
            : new Error(ErrorCode.NotInitialized, "Initialize the platform before creating a window."u8);
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        if (OperatingSystem.IsMacOS() && !Threads.IsMain)
        {
            Checks.Fail("A Window was destroyed on another thread than the one that the program starts on."u8);
            return;
        }

        AppKit.DestroyWindow(_handle);
    }

    internal bool TakeChangedDrawableSize(out CGSize size)
    {
        var changed = Interlocked.Exchange(ref State.ChangedDrawableSize, 0);
        size = new CGSize
        {
            Width = changed >> 32,
            Height = (uint)changed
        };
        return changed != 0;
    }
}
