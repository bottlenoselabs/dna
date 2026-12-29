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

    public bool IsAlive => Display.Windows.IsAlive && Display.Windows.Contains(_id);

    public bool IsCloseRequested => Volatile.Read(ref State.IsCloseRequested);

    public bool IsVisible => Volatile.Read(ref State.IsVisible);

    internal bool IsFullScreenToChange
    {
        get
        {
            ref var state = ref State;
            return Volatile.Read(ref state.IsVisible) &&
                !Volatile.Read(ref state.IsChangingFullScreen) &&
                Volatile.Read(ref state.IsFullScreen) != App.IsFullScreen;
        }
    }

    internal int DisplayFrameRate => Volatile.Read(ref State.DisplayFrameRate);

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

            return ref Display.Windows.Get(_id);
        }
    }

    internal bool TryGetDrawableSize(out int width, out int height)
    {
        var size = Volatile.Read(ref State.DrawableSize);
        width = (int)(size >> 32);
        height = (int)size;
        return size != 0;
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
