// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Window
{
    private readonly Id<WindowState> _id;

    internal Window(Id<WindowState> id)
    {
        _id = id;
    }

    public bool IsAlive => Platform.Windows.IsAlive && Platform.Windows.Contains(_id);

    public bool IsCloseRequested => Volatile.Read(ref State.IsCloseRequested);

    public bool IsVisible => Volatile.Read(ref State.IsVisible);

    internal nint Handle => State.Window;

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

            return ref Platform.Windows.Get(_id);
        }
    }

    public static Result<Window> Create(scoped in WindowOptions options)
    {
        if (!Platform.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the platform before creating a window."u8);
        }

        return Platform.IsOnWindowThread()
            ? Platform.CreateWindow(options)
            : new Error(ErrorCode.NotSupported, "A window has to be made on the thread that initialized the platform."u8);
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        if (!Platform.IsOnWindowThread())
        {
            Checks.Fail("A Window was destroyed on another thread than the one that initialized the platform."u8);
            return;
        }

        Platform.DestroyWindow(_id);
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
