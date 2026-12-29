// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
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

    public static void BeginDock(EditorUiDock dock, ref float size)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("EditorUi.BeginDock was called inside a window: a dock goes before or after the windows."u8);
            return;
        }

        if (dock == EditorUiDock.None || GetDockBody(ref state, dock).Size != Vector2.Zero)
        {
            Checks.Fail("EditorUi.BeginDock takes a side of the screen that no other dock has in this frame."u8);
            return;
        }

        var index = FindOrAddWindow(Ui.GetId(GetDockName(dock)), default);
        if (index < 0)
        {
            return;
        }

        ref var window = ref state.Windows[index];
        BeginWindowLayer(index, UiLayerLevel.Dock);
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
        window.LastFrame = ui.FrameCount;
        Ui.AddRectangle(ground, Ui.Colors.BackgroundViewport);
        if (isSplitterLit)
        {
            Ui.AddRectangle(GetSplitter(dock, ground), Ui.Colors.Accent);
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
        state.Tabs = new EditorUiTabs
        {
            Bar = panel with { Size = new Vector2(panel.Size.X, TabHeight) },
            Left = panel.Position.X,
            WidthShare = neededWidth > tabsWidth ? tabsWidth / neededWidth : 1
        };
        Ui.PushClip(state.Tabs.Bar);
    }

    public static bool Tab(
        ReadOnlySpan<byte> label,
        ref bool isOpen,
        ref EditorUiDock dock,
        in EditorUiTabOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.WindowIndex < 0 || !state.Windows[state.WindowIndex].IsDock)
        {
            Checks.Fail("EditorUi.Tab goes between EditorUi.BeginDock and EditorUi.EndDock."u8);
            return false;
        }

        ref var tabs = ref state.Tabs;
        var id = Ui.GetId(label);
        var text = Ui.GetLabel(label);
        var badgeText = options.BadgeCount > 0 ? WriteBadgeText(options.BadgeCount) : default;
        var badgeWidth = badgeText.IsEmpty ? 0 : MathF.Ceiling(GetBadgeWidth(badgeText));
        var badgeRoom = badgeText.IsEmpty ? 0 : Sizes.Space1 + badgeWidth;
        var neededWidth = TabPaddingX + MathF.Ceiling(Ui.MeasureText(text).X) + badgeRoom + Sizes.Space1 + WindowButtonSize + TabButtonRight;
        var tab = new UiRectangle
        {
            Position = new Vector2(tabs.Left, tabs.Bar.Position.Y),
            Size = new Vector2(MathF.Floor(neededWidth * tabs.WidthShare), TabHeight)
        };
        tabs.Left += tab.Size.X;
        tabs.NeededWidth += neededWidth;
        Ui.PushHash(id);
        var closeId = Ui.GetId("#close"u8);
        Ui.PopId();
        var closeButton = new UiRectangle
        {
            Position = tab.Position + new Vector2(tab.Size.X - TabButtonRight - WindowButtonSize, TabButtonTop),
            Size = new Vector2(WindowButtonSize)
        };
        var isClosed = Ui.Press(
            closeId,
            closeButton,
            out var isCloseHovered,
            out _);
        var isChosen = Ui.Press(
            id,
            tab,
            out var isHovered,
            out var isHeld);
        var isChosenByKeys = tabs.IsNextChosen || state.TabToChooseId == id;
        if (isChosenByKeys)
        {
            ui.FocusedId = id;
            state.TabToChooseId = 0;
            tabs.IsNextChosen = false;
        }

        var isShownActive = options.IsActive || isChosen || isChosenByKeys;
        var isFocused = false;
        if (isShownActive)
        {
            _ = Ui.Focus(id, out isFocused);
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
        Ui.PushHash(id);
        if (isShownActive)
        {
            var menuId = Ui.GetId("#move"u8);
            var menuButton = GetDockMenuButton(tabs.Bar);
            var isMenuClicked = Ui.Press(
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

        Ui.PopId();
        if (isHeld)
        {
            DragTab(
                ref state,
                label,
                ref dock);
        }

        if (dock != previousDock)
        {
            state.MovedWindowId = Ui.GetWindowId(label);
        }

        isOpen = !isClosed;
        return !isClosed && (isChosen || isChosenByKeys);
    }

    public static void EndDock()
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || !state.Windows[state.WindowIndex].IsDock)
        {
            Checks.Fail("EditorUi.EndDock was called without an EditorUi.BeginDock."u8);
            return;
        }

        state.Windows[state.WindowIndex].ContentSize = new Vector2(state.Tabs.NeededWidth, 0);
        Ui.PopClip();
        _ = Ui.Focus(Ui.GetId(SplitterName), out _);
        EndWindowLayer();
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
        ref EditorUiState state,
        ref EditorUiTabs tabs,
        uint id)
    {
        ref var ui = ref Ui.State;
        if (ui.Keys.Id != id)
        {
            return;
        }

        if (ui.Keys.Arrows.X < 0)
        {
            state.TabToChooseId = tabs.PreviousId;
        }
        else if (ui.Keys.Arrows.X > 0)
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
            Ui.AddRectangle(tab, Ui.Colors.Accent, options);
            Ui.AddRectangle(underMarker, Ui.Colors.BackgroundPanel);
        }
        else if (isHovered)
        {
            Ui.AddRectangle(tab, Ui.Colors.BackgroundRaised);
        }

        var clip = tab with { Size = new Vector2(Math.Max(textRight - tab.Position.X, 0), tab.Size.Y) };
        Ui.PushClip(clip);
        Ui.AddText(
            tab.Position + new Vector2(TabPaddingX, HeaderTextTop),
            text,
            isActive || isHovered ? Ui.Colors.Text : Ui.Colors.TextMuted);
        Ui.PopClip();
    }

    private static UiRectangle GetFreeArea()
    {
        return new UiRectangle
        {
            Position = Ui.FreeArea.Position / Ui.Scale,
            Size = Ui.FreeArea.Size / Ui.Scale
        };
    }

    private static void BeginDockedWindow(ref EditorUiWindow window, in UiRectangle body)
    {
        window.IsFitted = false;
        window.Position = body.Position;
        window.Size = body.Size;
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRoundBottom(Sizes.RadiusMedium) };
        Ui.AddRectangle(body, Ui.Colors.BackgroundPanel, options);
    }

    private static float ResizeDock(
        ref EditorUiState state,
        EditorUiDock dock,
        ref float size,
        out bool isLit)
    {
        ref var ui = ref Ui.State;
        var largestSize = GetLargestDockSize(ref state, dock);
        var shownSize = MathF.Floor(Math.Min(size, largestSize));
        var shownGround = GetDockGround(
            ref state,
            dock,
            shownSize);
        var splitter = GetSplitter(dock, shownGround);
        var id = Ui.GetId(SplitterName);
        _ = Ui.Press(
            id,
            splitter,
            out var isHovered,
            out var isHeld);
        isLit = isHovered || isHeld || ui.FocusedId == id;
        var inward = GetInwardDirection(dock);
        var wantedSize = shownSize;
        if (isHeld)
        {
            var mouseDistance = Vector2.Dot(ui.MousePosition, inward);
            if (ui.IsPressed)
            {
                state.DockGrabOffset = shownSize - mouseDistance;
            }

            wantedSize = mouseDistance + state.DockGrabOffset;
        }
        else if (ui.Keys.Id == id)
        {
            wantedSize += Vector2.Dot(ui.Keys.Arrows, inward) * (ui.Keys.IsShiftDown ? WindowShiftKeyStep : WindowKeyStep);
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
        ref EditorUiState state,
        EditorUiDock dock,
        float size)
    {
        var ground = GetDockGround(
            ref state,
            dock,
            size);
        switch (dock)
        {
            case EditorUiDock.Left:
                state.DockSizes.Left = size;
                break;
            case EditorUiDock.Right:
                state.DockSizes.Right = size;
                break;
            default:
                state.DockSizes.Bottom = size;
                break;
        }

        UpdateFreeArea();

        return ground;
    }

    private static float GetLargestDockSize(ref EditorUiState state, EditorUiDock dock)
    {
        ref var ui = ref Ui.State;
        return dock == EditorUiDock.Bottom ? Ui.FreeArea.Size.Y / Ui.Scale * LargestDockHeightShare : Ui.Size.X * LargestDockWidthShare;
    }

    private static UiRectangle GetDockGround(
        ref EditorUiState state,
        EditorUiDock dock,
        float size)
    {
        ref var ui = ref Ui.State;
        var free = Ui.FreeArea;
        var position = free.Position / Ui.Scale;
        var freeSize = free.Size / Ui.Scale;
        return dock switch
        {
            EditorUiDock.Left => new UiRectangle
            {
                Position = position,
                Size = new Vector2(size, freeSize.Y)
            },
            EditorUiDock.Right => new UiRectangle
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

    private static void UpdateFreeArea()
    {
        ref var state = ref State;
        var menuBarHeight = IsBarInFrame(MenuBarIndex) ? MenuBarHeight : 0;
        var toolbarHeight = IsBarInFrame(ToolbarIndex) ? ToolbarHeight : 0;
        var screenSize = Ui.Size * Ui.Scale;
        var lowestTop = Math.Max(screenSize.Y - 1, 0);
        var top = Math.Min((menuBarHeight + toolbarHeight) * Ui.Scale, lowestTop);
        var topLeft = new Vector2(state.DockSizes.Left * Ui.Scale, top);
        var statusBarHeight = IsBarInFrame(StatusBarIndex) ? StatusBarHeight : 0;
        var bottomRight = new Vector2(state.DockSizes.Right, state.DockSizes.Bottom + statusBarHeight) * Ui.Scale;
        Ui.FreeArea = new GpuViewport
        {
            Position = topLeft,
            Size = Vector2.Max(screenSize - topLeft - bottomRight, Vector2.One)
        };
    }

    private static UiRectangle GetSplitter(EditorUiDock dock, in UiRectangle ground)
    {
        return new UiRectangle
        {
            Position = dock == EditorUiDock.Left ? ground.Position + new Vector2(ground.Size.X - DockGap, 0) : ground.Position,
            Size = dock == EditorUiDock.Bottom ? new Vector2(ground.Size.X, DockGap) : new Vector2(DockGap, ground.Size.Y)
        };
    }

    private static Vector2 GetInwardDirection(EditorUiDock dock)
    {
        return dock switch
        {
            EditorUiDock.Left => new Vector2(1, 0),
            EditorUiDock.Right => new Vector2(-1, 0),
            _ => new Vector2(0, -1)
        };
    }

    private static UiRectangle GetDockPanel(EditorUiDock dock, in UiRectangle ground)
    {
        var gap = dock == EditorUiDock.Bottom ? new Vector2(0, DockGap) : new Vector2(DockGap, 0);
        return new UiRectangle
        {
            Position = dock == EditorUiDock.Left ? ground.Position : ground.Position + gap,
            Size = ground.Size - gap
        };
    }

    private static ref UiRectangle GetDockBody(ref EditorUiState state, EditorUiDock dock)
    {
        switch (dock)
        {
            case EditorUiDock.Left:
                return ref state.DockBodies.Left;
            case EditorUiDock.Right:
                return ref state.DockBodies.Right;
            default:
                return ref state.DockBodies.Bottom;
        }
    }

    private static ReadOnlySpan<byte> GetDockName(EditorUiDock dock)
    {
        return dock switch
        {
            EditorUiDock.Left => "#left dock"u8,
            EditorUiDock.Right => "#right dock"u8,
            _ => "#bottom dock"u8
        };
    }

    private static void KeepInFreeArea(ref EditorUiWindow window)
    {
        ref var state = ref State;
        ref readonly var docks = ref state.LastDockSizes;
        window.Position = window.WantedPosition;
        var bottom = docks.Bottom + (IsBarShown(StatusBarIndex) ? StatusBarHeight : 0);
        if (bottom > 0)
        {
            window.Position.Y = Math.Min(window.Position.Y, Ui.Size.Y - bottom - Sizes.HeaderHeight);
        }

        if (docks.Right > 0)
        {
            window.Position.X = Math.Min(window.Position.X, Ui.Size.X - docks.Right - window.Size.X);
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
