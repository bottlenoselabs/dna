// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float SmallestDockSize = 120;
    private const float LargestDockSize = 640;
    private const float LargestDockWidthShare = 1f / 3;
    private const float LargestDockHeightShare = 1f / 2;
    private const float TabMarkerHeight = 2;

    private static float DockGap => Sizes.Space1;

    private static float TabHeight => Sizes.HeaderHeight;

    private static float TabPaddingX => Sizes.Space2;

    private static float TabButtonTop => (TabHeight - WindowButtonSize) / 2;

    private static float TabButtonRight => Sizes.Space1;

    private static ReadOnlySpan<byte> SplitterName => "#splitter"u8;

    public static TimeSpan ElapsedTime => State.ElapsedTime;

    public static GpuViewport FreeArea
    {
        get
        {
            ref var state = ref State;
            var menuBarHeight = IsBarInFrame(MenuBarIndex) ? MenuBarHeight : 0;
            var toolbarHeight = IsBarInFrame(ToolbarIndex) ? ToolbarHeight : 0;
            var lowestTop = Math.Max(state.ScreenSize.Y - 1, 0);
            var top = Math.Min((menuBarHeight + toolbarHeight) * state.Scale, lowestTop);
            var topLeft = new Vector2(state.DockSizes.Left * state.Scale, top);
            var bottomRight = new Vector2(state.DockSizes.Right, state.DockSizes.Bottom) * state.Scale;
            return new GpuViewport
            {
                Position = topLeft,
                Size = state.ScreenSize - topLeft - bottomRight
            };
        }
    }

    public static void BeginDock(UiDock dock, ref float size)
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginDock was called inside a window: a dock goes before or after the windows."u8);
            return;
        }

        if (dock == UiDock.None || GetDockBody(ref state, dock).Size != Vector2.Zero)
        {
            Checks.Fail("Ui.BeginDock takes a side of the screen that no other dock has in this frame."u8);
            return;
        }

        var index = FindOrAddWindow(GetId(GetDockName(dock)), default);
        if (index < 0)
        {
            return;
        }

        ref var window = ref state.Windows[index];
        state.WindowIndex = index;
        StartQuadRun(index);
        PushHash(window.Id);
        var shownSize = ResizeDock(
            ref state,
            dock,
            ref size,
            out var isSplitterLit);
        var ground = TakeFreeArea(
            ref state,
            dock,
            shownSize);
        window.IsDock = true;
        window.Position = ground.Position;
        window.Size = ground.Size;
        window.LastFrame = state.FrameCount;
        AddRectangle(ground, Colors.BackgroundViewport);
        if (isSplitterLit)
        {
            AddRectangle(GetSplitter(dock, ground), Colors.Accent);
        }

        var panel = GetDockPanel(dock, ground);
        ref var body = ref GetDockBody(ref state, dock);
        body = new UiRectangle
        {
            Position = panel.Position + new Vector2(0, TabHeight),
            Size = new Vector2(Math.Max(panel.Size.X, 1), Math.Max(panel.Size.Y - TabHeight, 1))
        };
        var neededWidth = window.ContentSize.X;
        var tabsWidth = Math.Max(panel.Size.X - TabHeight, 1);
        state.Tabs = new UiTabs
        {
            Bar = panel with { Size = new Vector2(panel.Size.X, TabHeight) },
            Left = panel.Position.X,
            WidthShare = neededWidth > tabsWidth ? tabsWidth / neededWidth : 1
        };
        PushClip(state.Tabs.Bar);
    }

    public static bool Tab(
        ReadOnlySpan<byte> label,
        ref bool isOpen,
        ref UiDock dock,
        in UiTabOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || !state.Windows[state.WindowIndex].IsDock)
        {
            Checks.Fail("Ui.Tab goes between Ui.BeginDock and Ui.EndDock."u8);
            return false;
        }

        ref var tabs = ref state.Tabs;
        var id = GetId(label);
        var text = GetLabel(label);
        var badgeText = options.BadgeCount > 0 ? WriteBadgeText(options.BadgeCount) : default;
        var badgeWidth = badgeText.IsEmpty ? 0 : MathF.Ceiling(GetBadgeWidth(badgeText));
        var badgeRoom = badgeText.IsEmpty ? 0 : Sizes.Space1 + badgeWidth;
        var neededWidth = TabPaddingX + MathF.Ceiling(MeasureText(text).X) + badgeRoom + Sizes.Space1 + WindowButtonSize + TabButtonRight;
        var tab = new UiRectangle
        {
            Position = new Vector2(tabs.Left, tabs.Bar.Position.Y),
            Size = new Vector2(MathF.Floor(neededWidth * tabs.WidthShare), TabHeight)
        };
        tabs.Left += tab.Size.X;
        tabs.NeededWidth += neededWidth;
        PushHash(id);
        var closeId = GetId("#close"u8);
        state.Ids.RemoveAt(state.Ids.Count - 1);
        var closeButton = new UiRectangle
        {
            Position = tab.Position + new Vector2(tab.Size.X - TabButtonRight - WindowButtonSize, TabButtonTop),
            Size = new Vector2(WindowButtonSize)
        };
        var isClosed = Press(
            closeId,
            closeButton,
            out var isCloseHovered,
            out _);
        var isChosen = Press(
            id,
            tab,
            out var isHovered,
            out var isHeld);
        var isChosenByKeys = tabs.IsNextChosen || state.TabToChooseId == id;
        if (isChosenByKeys)
        {
            state.FocusedId = id;
            state.TabToChooseId = 0;
            tabs.IsNextChosen = false;
        }

        var isShownActive = options.IsActive || isChosen || isChosenByKeys;
        var isFocused = false;
        if (isShownActive)
        {
            _ = Focus(id, out isFocused);
            ChooseNeighborWithKeys(
                ref state,
                ref tabs,
                id);
        }

        tabs.PreviousId = id;
        DrawTab(
            tab,
            text,
            closeButton.Position.X - badgeRoom,
            isShownActive,
            isHovered);
        if (!badgeText.IsEmpty)
        {
            var badge = new UiRectangle
            {
                Position = new Vector2(closeButton.Position.X - Sizes.Space1 - badgeWidth, tab.Position.Y + ((TabHeight - BadgeHeight) / 2)),
                Size = new Vector2(badgeWidth, BadgeHeight)
            };
            DrawBadge(badge, badgeText, options.BadgeStatus);
        }

        isClosed |= ShowCloseButton(
            closeId,
            closeButton,
            isCloseHovered,
            isShownActive);
        if (isFocused)
        {
            AddFocusOutline(tab, Sizes.RadiusMedium, RowFocusOffset);
        }

        var previousDock = dock;
        PushHash(id);
        if (isShownActive)
        {
            var menuId = GetId("#move"u8);
            var menuButton = GetDockMenuButton(tabs.Bar);
            var isMenuClicked = Press(
                menuId,
                menuButton,
                out var isMenuHovered,
                out _);
            ShowDockMenu(
                menuId,
                menuButton,
                ref dock,
                isMenuClicked,
                isMenuHovered);
        }

        state.Ids.RemoveAt(state.Ids.Count - 1);
        if (isHeld)
        {
            DragTab(
                ref state,
                label,
                ref dock);
        }

        if (dock != previousDock)
        {
            state.MovedWindowId = GetWindowId(label);
        }

        isOpen = !isClosed;
        return !isClosed && (isChosen || isChosenByKeys);
    }

    public static void EndDock()
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || !state.Windows[state.WindowIndex].IsDock)
        {
            Checks.Fail("Ui.EndDock was called without a Ui.BeginDock."u8);
            return;
        }

        state.Windows[state.WindowIndex].ContentSize = new Vector2(state.Tabs.NeededWidth, 0);
        PopClip();
        _ = Focus(GetId(SplitterName), out _);
        state.Ids.RemoveAt(state.Ids.Count - 1);
        EndWindowQuads();
    }

    private static UiRectangle GetDockMenuButton(in UiRectangle bar)
    {
        return new UiRectangle
        {
            Position = bar.Position + new Vector2(bar.Size.X - TabButtonRight - WindowButtonSize, TabButtonTop),
            Size = new Vector2(WindowButtonSize)
        };
    }

    private static void ChooseNeighborWithKeys(
        ref UiState state,
        ref UiTabs tabs,
        uint id)
    {
        if (state.Keys.Id != id)
        {
            return;
        }

        if (state.Keys.Arrows.X < 0)
        {
            state.TabToChooseId = tabs.PreviousId;
        }
        else if (state.Keys.Arrows.X > 0)
        {
            tabs.IsNextChosen = true;
        }
    }

    private static void DrawTab(
        in UiRectangle tab,
        ReadOnlySpan<byte> text,
        float textRight,
        bool isActive,
        bool isHovered)
    {
        if (isActive)
        {
            var options = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(Sizes.RadiusMedium) };
            var underMarker = new UiRectangle
            {
                Position = tab.Position + new Vector2(0, TabMarkerHeight),
                Size = tab.Size - new Vector2(0, TabMarkerHeight)
            };
            AddRectangle(tab, Colors.Accent, options);
            AddRectangle(underMarker, Colors.BackgroundPanel);
        }
        else if (isHovered)
        {
            AddRectangle(tab, Colors.BackgroundRaised);
        }

        var clip = tab with { Size = new Vector2(Math.Max(textRight - tab.Position.X, 0), tab.Size.Y) };
        PushClip(clip);
        AddText(
            tab.Position + new Vector2(TabPaddingX, HeaderTextTop),
            text,
            isActive || isHovered ? Colors.Text : Colors.TextMuted);
        PopClip();
    }

    private static void BeginDockedWindow(ref UiWindow window, UiDock dock)
    {
        ref var state = ref State;
        var body = GetDockBody(ref state, dock);
        window.IsFitted = false;
        window.Position = body.Position;
        window.Size = body.Size;
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRoundBottom(Sizes.RadiusMedium) };
        AddRectangle(body, Colors.BackgroundPanel, options);
    }

    private static float ResizeDock(
        ref UiState state,
        UiDock dock,
        ref float size,
        out bool isLit)
    {
        var largestSize = GetLargestDockSize(ref state, dock);
        var shownSize = MathF.Floor(Math.Min(size, largestSize));
        var shownGround = GetDockGround(
            ref state,
            dock,
            shownSize);
        var splitter = GetSplitter(dock, shownGround);
        var id = GetId(SplitterName);
        _ = Press(
            id,
            splitter,
            out var isHovered,
            out var isHeld);
        isLit = isHovered || isHeld || state.FocusedId == id;
        var inward = GetInwardDirection(dock);
        var wantedSize = shownSize;
        if (isHeld)
        {
            var mouseDistance = Vector2.Dot(state.MousePosition, inward);
            if (state.IsPressed)
            {
                state.DockGrabOffset = shownSize - mouseDistance;
            }

            wantedSize = mouseDistance + state.DockGrabOffset;
        }
        else if (state.Keys.Id == id)
        {
            wantedSize += Vector2.Dot(state.Keys.Arrows, inward) * (state.Keys.IsShiftDown ? WindowShiftKeyStep : WindowKeyStep);
        }

        if (wantedSize == shownSize)
        {
            return shownSize;
        }

        var largestWantedSize = Math.Min(LargestDockSize, largestSize);
        size = MathF.Floor(Math.Min(Math.Max(wantedSize, SmallestDockSize), largestWantedSize));
        return size;
    }

    private static UiRectangle TakeFreeArea(
        ref UiState state,
        UiDock dock,
        float size)
    {
        var ground = GetDockGround(
            ref state,
            dock,
            size);
        switch (dock)
        {
            case UiDock.Left:
                state.DockSizes.Left = size;
                break;
            case UiDock.Right:
                state.DockSizes.Right = size;
                break;
            default:
                state.DockSizes.Bottom = size;
                break;
        }

        return ground;
    }

    private static float GetLargestDockSize(ref UiState state, UiDock dock)
    {
        return dock == UiDock.Bottom ? FreeArea.Size.Y / state.Scale * LargestDockHeightShare : Size.X * LargestDockWidthShare;
    }

    private static UiRectangle GetDockGround(
        ref UiState state,
        UiDock dock,
        float size)
    {
        var free = FreeArea;
        var position = free.Position / state.Scale;
        var freeSize = free.Size / state.Scale;
        return dock switch
        {
            UiDock.Left => new UiRectangle
            {
                Position = position,
                Size = new Vector2(size, freeSize.Y)
            },
            UiDock.Right => new UiRectangle
            {
                Position = position + new Vector2(freeSize.X - size, 0),
                Size = new Vector2(size, freeSize.Y)
            },
            _ => new UiRectangle
            {
                Position = position + new Vector2(0, freeSize.Y - size),
                Size = new Vector2(freeSize.X, size)
            }
        };
    }

    private static UiRectangle GetSplitter(UiDock dock, in UiRectangle ground)
    {
        return new UiRectangle
        {
            Position = dock == UiDock.Left ? ground.Position + new Vector2(ground.Size.X - DockGap, 0) : ground.Position,
            Size = dock == UiDock.Bottom ? new Vector2(ground.Size.X, DockGap) : new Vector2(DockGap, ground.Size.Y)
        };
    }

    private static Vector2 GetInwardDirection(UiDock dock)
    {
        return dock switch
        {
            UiDock.Left => new Vector2(1, 0),
            UiDock.Right => new Vector2(-1, 0),
            _ => new Vector2(0, -1)
        };
    }

    private static UiRectangle GetDockPanel(UiDock dock, in UiRectangle ground)
    {
        var gap = dock == UiDock.Bottom ? new Vector2(0, DockGap) : new Vector2(DockGap, 0);
        return new UiRectangle
        {
            Position = dock == UiDock.Left ? ground.Position : ground.Position + gap,
            Size = ground.Size - gap
        };
    }

    private static ref UiRectangle GetDockBody(ref UiState state, UiDock dock)
    {
        switch (dock)
        {
            case UiDock.Left:
                return ref state.DockBodies.Left;
            case UiDock.Right:
                return ref state.DockBodies.Right;
            default:
                return ref state.DockBodies.Bottom;
        }
    }

    private static ReadOnlySpan<byte> GetDockName(UiDock dock)
    {
        return dock switch
        {
            UiDock.Left => "#left dock"u8,
            UiDock.Right => "#right dock"u8,
            _ => "#bottom dock"u8
        };
    }

    private static void KeepInFreeArea(ref UiWindow window)
    {
        ref var state = ref State;
        ref readonly var docks = ref state.LastDockSizes;
        window.Position = window.WantedPosition;
        if (docks.Bottom > 0)
        {
            window.Position.Y = Math.Min(window.Position.Y, Size.Y - docks.Bottom - Sizes.HeaderHeight);
        }

        if (docks.Right > 0)
        {
            window.Position.X = Math.Min(window.Position.X, Size.X - docks.Right - window.Size.X);
        }

        if (docks.Left > 0)
        {
            window.Position.X = Math.Max(window.Position.X, docks.Left);
        }

        if (IsBarShown(MenuBarIndex) || IsBarShown(ToolbarIndex))
        {
            window.Position.Y = Math.Max(window.Position.Y, GetBarsBottom());
        }
    }
}
