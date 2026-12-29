// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiWindow
{
    public uint Id;
    public Vector2 Position;
    public Vector2 WantedPosition;
    public Vector2 Size;
    public Vector2 ContentSize;
    public float TitleWidth;
    public float Scroll;
    public float FooterHeight;
    public float Padding;
    public float HighestTop;
    public long LastFrame;
    public bool IsPopup;
    public bool IsMenuBar;
    public bool IsToolbar;
    public bool IsDialog;
    public bool IsDock;
    public bool IsDocked;
    public bool IsClosable;
    public bool HasDockMenu;
    public bool IsCollapsed;
    public bool IsFitted;
    public bool IsHidden;
    public bool IsScrolling;
    public bool IsFollowingEnd;
    public bool IsScrolledUp;
    public bool IsInFooter;
    public bool HasCheckColumn;
}
