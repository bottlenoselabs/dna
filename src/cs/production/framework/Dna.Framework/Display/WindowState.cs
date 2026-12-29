// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct WindowState
{
    public nint Window;
    public nint Layer;
    public long DrawableSize;
    public long ChangedDrawableSize;
    public int DisplayFrameRate;
    public Win32WindowPlacement PlacementBeforeFullScreen;
    public bool IsVisible;
    public bool IsFullScreen;
    public bool IsChangingFullScreen;
    public bool IsCloseRequested;
}
