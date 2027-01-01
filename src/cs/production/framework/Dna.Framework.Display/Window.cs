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

    public bool IsAlive => Display.Windows.IsAlive && Display.Windows.Contains(_handle);

    public bool IsCloseRequested => Volatile.Read(ref State.IsCloseRequested);

    public bool IsVisible => Volatile.Read(ref State.IsVisible);

    internal bool IsFocused => Volatile.Read(ref State.IsFocused);

    internal bool IsFullScreenToChange
    {
        get
        {
            ref var state = ref State;
            return Volatile.Read(ref state.IsVisible) &&
                !Volatile.Read(ref state.IsChangingFullScreen) &&
                Volatile.Read(ref state.IsFullScreen) != Display.IsFullScreen;
        }
    }

    internal int DisplayFrameRate => Volatile.Read(ref State.DisplayFrameRate);

    internal nint SystemWindow => State.Window;

    internal nint SurfaceHandle => TargetPlatform.IsMacOS ? State.Layer : State.Window;

    private ref WindowState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A Window was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<WindowState>();
            }

            return ref Display.Windows.Get(_handle);
        }
    }

    public void GetSizeInPixels(out int width, out int height)
    {
        var size = Volatile.Read(ref State.SizeInPixels);
        width = (int)(size >> 32);
        height = (int)size;
    }
}
