// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumWindowCount = 32;
    private const int FixedWindowCount = 4;
    private const float WindowPadding = UiSizes.Space3;
    private const float WindowInnerRadius = UiSizes.RadiusLarge - UiSizes.BorderWidth;
    private const float WindowButtonSize = 20;
    private const float WindowButtonInset = (UiSizes.HeaderHeight - WindowButtonSize) / 2;
    private const float WindowTitleLeft = WindowButtonInset + WindowButtonSize + UiSizes.Space1;
    private const float FirstWindowOffset = UiSizes.Space4;
    private const float MinimumWindowWidth = 32;
    private const float ScreenMargin = UiSizes.Space4;
    private const float ScrollbarWidth = UiSizes.Space2;
    private const float ScrollbarThumbWidth = UiSizes.Space1;
    private const float ScrollbarThumbInset = (ScrollbarWidth - ScrollbarThumbWidth) / 2;
    private const float MinimumScrollbarThumbHeight = UiSizes.Space2;
    private const float LinesPerWheelNotch = 3;
    private const float WindowKeyStep = UiSizes.Space2;
    private const float WindowShiftKeyStep = UiSizes.Space2 * 4;

    public static bool BeginWindow(ReadOnlySpan<byte> title, in UiWindowOptions options)
    {
        var isOpen = true;
        var dock = UiDock.None;
        return BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            false,
            false);
    }

    public static bool BeginWindow(
        ReadOnlySpan<byte> title,
        ref bool isOpen,
        in UiWindowOptions options)
    {
        var dock = UiDock.None;
        return isOpen && BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            true,
            false);
    }

    public static bool BeginWindow(
        ReadOnlySpan<byte> title,
        ref bool isOpen,
        ref UiDock dock,
        in UiWindowOptions options)
    {
        return isOpen && BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            true,
            true);
    }

    public static Vector2 GetWindowPosition(ReadOnlySpan<byte> title)
    {
        ref var state = ref State;
        var id = GetWindowId(title);
        for (var i = FixedWindowCount; i < state.Windows.Count; i++)
        {
            if (state.Windows[i].Id == id)
            {
                return state.Windows[i].WantedPosition;
            }
        }

        return Vector2.Zero;
    }

    private static bool BeginWindow(
        ReadOnlySpan<byte> title,
        ref bool isOpen,
        ref UiDock dock,
        in UiWindowOptions options,
        bool isClosable,
        bool hasDockMenu)
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginWindow was called again before Ui.EndWindow: windows can't be inside each other."u8);
            return false;
        }

        var id = GetId(title);
        if (state.MovedWindowId == id)
        {
            return false;
        }

        if (dock != UiDock.None && GetDockBody(ref state, dock).Size == Vector2.Zero)
        {
            Checks.Fail("Ui.BeginWindow has a dock that Ui.BeginDock wasn't called for in this frame."u8);
            return false;
        }

        var index = FindOrAddWindow(id, options);
        if (index < 0)
        {
            return false;
        }

        state.WindowIndex = index;
        StartQuadRun(index);
        ref var window = ref state.Windows[index];
        var wasDocked = window.IsDocked;
        window.IsDocked = dock != UiDock.None;
        var isUnmeasured = window.LastFrame == 0 || wasDocked;
        window.IsHidden = isUnmeasured && options.Size == Vector2.Zero && !window.IsDocked;
        window.IsClosable = isClosable;
        window.HasDockMenu = hasDockMenu;
        if (!window.IsDocked)
        {
            StartFloating(ref window, wasDocked);
        }

        var isShownAgain = window.LastFrame != state.FrameCount - 1;
        window.LastFrame = state.FrameCount;
        if (isShownAgain || (state.IsPressed && state.WindowUnderMouseId == id))
        {
            state.TopOrder++;
            window.Order = state.TopOrder;
        }

        PushHash(id);
        if (window.IsDocked)
        {
            BeginDockedWindow(ref window, dock);
        }
        else if (!BeginFloatingWindow(
            ref window,
            GetLabel(title),
            ref isOpen,
            ref dock,
            options))
        {
            state.Ids.RemoveAt(state.Ids.Count - 1);
            EndWindowQuads();
            return false;
        }

        var titleHeight = window.IsDocked ? 0 : UiSizes.HeaderHeight;
        var body = new UiRectangle
        {
            Position = window.Position + new Vector2(0, titleHeight),
            Size = window.Size - new Vector2(0, titleHeight)
        };
        var contentWidth = window.Size.X - (WindowPadding * 2);
        if (Scroll(
            ref window,
            body,
            WindowPadding))
        {
            contentWidth -= ScrollbarWidth;
            body = body with
            {
                Size = body.Size - new Vector2(ScrollbarWidth, 0)
            };
        }

        PushClip(body);
        BeginLayout(
            body.Position + new Vector2(WindowPadding, WindowPadding - window.Scroll),
            contentWidth,
            ItemSpacingY);
        return true;
    }

    private static bool BeginFloatingWindow(
        ref UiWindow window,
        ReadOnlySpan<byte> label,
        ref bool isOpen,
        ref UiDock dock,
        in UiWindowOptions options)
    {
        window.Size = GetWindowSize(ref window, options, label);
        var isCloseHovered = false;
        var closeId = GetId("#close"u8);
        var isClosed = window.IsClosable && Press(
            closeId,
            GetCloseButton(window),
            out isCloseHovered,
            out _);
        var isMenuHovered = false;
        var menuId = GetId("#move"u8);
        var menuButton = GetWindowMenuButton(window);
        var isMenuClicked = window.HasDockMenu && Press(
            menuId,
            menuButton,
            out isMenuHovered,
            out _);
        HandleTitle(ref window, out var isButtonHovered, out var isFocused);
        DrawTitle(
            window,
            label,
            isButtonHovered,
            isFocused);
        if (window.HasDockMenu)
        {
            ShowDockMenu(
                menuId,
                menuButton,
                ref dock,
                isMenuClicked,
                isMenuHovered);
        }

        if (window.IsClosable)
        {
            isClosed |= ShowCloseButton(
                closeId,
                GetCloseButton(window),
                isCloseHovered,
                true);
            isOpen = !isClosed;
        }

        return !window.IsCollapsed;
    }

    private static void StartFloating(ref UiWindow window, bool wasDocked)
    {
        ref var state = ref State;
        if (wasDocked)
        {
            window.ContentSize = Vector2.Zero;
            window.Scroll = 0;
            window.Position = window.WantedPosition;
        }

        if (state.DroppedWindowId == window.Id)
        {
            window.WantedPosition = state.DropPosition;
            window.HighestTop = state.DropPosition.Y;
            window.Position = state.DropPosition;
            state.DroppedWindowId = 0;
        }
    }

    public static void EndWindow()
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true."u8);
            return;
        }

        ref var window = ref state.Windows[state.WindowIndex];
        if (window.IsPopup)
        {
            Checks.Fail("Ui.EndWindow was called before Ui.EndDropdown."u8);
            return;
        }

        if (window.IsMenuBar)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true: the menu bar ends with Ui.EndMenuBar."u8);
            return;
        }

        if (window.IsToolbar)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true: the toolbar ends with Ui.EndToolbar."u8);
            return;
        }

        if (window.IsDialog)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true: a dialog ends with Ui.EndDialog."u8);
            return;
        }

        if (window.IsDock)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true: a dock ends with Ui.EndDock."u8);
            return;
        }

        window.ContentSize = EndLayout();
        if (window.IsFitted)
        {
            window.Size = GetFittedSize(window);
        }

        PopClip();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        EndWindowQuads();
    }

    private static void InitializeWindows()
    {
        ref var state = ref State;
        state.DockSizes = default;
        state.TabToChooseId = 0;
        state.DroppedWindowId = 0;
        state.Windows = ArrayFixed.Create<UiWindow>(Memory.Allocator, MaximumWindowCount + FixedWindowCount);
        state.Ids = ArrayFixed.Create<uint>(Memory.Allocator, MaximumIdDepth);
        state.WindowIndex = -1;
        state.TopOrder = 0;
        state.WindowUnderMouseId = 0;
        InitializePopups();
        InitializeMenuBar();
        InitializeDialogs();
        InitializeToolbar();
    }

    private static void ShutdownWindows()
    {
        ref var state = ref State;
        state.Ids.Destroy();
        state.Windows.Destroy();
        state.Ids = default;
        state.Windows = default;
    }

    private static void BeginWindows()
    {
        ref var state = ref State;
        state.WindowIndex = -1;
        state.Ids.Clear();
        ClosePopupThatWasntShown();
        BeginDialogs(ref state);
        state.WindowUnderMouseId = FindWindowIdAt(state.MousePosition, state.FrameCount - 1);
    }

    private static uint FindWindowIdAt(Vector2 position, long frameCount)
    {
        ref var state = ref State;
        var top = -1;
        for (var i = 0; i < state.Windows.Count; i++)
        {
            ref readonly var window = ref state.Windows[i];
            var isReachable = !state.IsModal || GetLayer(window) >= DialogLayer;
            var isUnderMouse = isReachable && window.LastFrame == frameCount && !window.IsHidden && Contains(GetWindowRectangle(window), position);
            if (isUnderMouse && (top < 0 || IsOver(window, state.Windows[top])))
            {
                top = i;
            }
        }

        return top < 0 ? 0 : state.Windows[top].Id;
    }

    private static bool IsOver(in UiWindow window, in UiWindow other)
    {
        var layer = GetLayer(window);
        var otherLayer = GetLayer(other);
        return layer == otherLayer ? window.Order > other.Order : layer > otherLayer;
    }

    private static int GetLayer(in UiWindow window)
    {
        if (window.IsPopup)
        {
            return DialogLayer + 1;
        }

        if (window.IsDialog)
        {
            return DialogLayer;
        }

        if (window.IsDock)
        {
            return -2;
        }

        if (window.IsDocked)
        {
            return -1;
        }

        return window.IsMenuBar || window.IsToolbar ? 1 : 0;
    }

    private static bool IsOverWindow(Vector2 position)
    {
        ref var state = ref State;
        foreach (ref readonly var window in state.Windows)
        {
            if (window.LastFrame == state.FrameCount && !window.IsHidden && Contains(GetWindowRectangle(window), position))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInWindowUnderMouse()
    {
        ref var state = ref State;
        return state.WindowIndex >= 0 && state.Windows[state.WindowIndex].Id == state.WindowUnderMouseId;
    }

    private static int CopyWindowQuads(Span<UiQuad> destination, int count)
    {
        ref var state = ref State;
        var previous = -1;
        var isMenuBarTextCopied = false;
        while (true)
        {
            var next = -1;
            for (var i = 0; i < state.Windows.Count; i++)
            {
                ref readonly var window = ref state.Windows[i];
                var isDrawn = window.LastFrame == state.FrameCount && !window.IsHidden;
                var isOverPrevious = previous < 0 || IsOver(window, state.Windows[previous]);
                if (isDrawn && isOverPrevious && (next < 0 || IsOver(state.Windows[next], window)))
                {
                    next = i;
                }
            }

            var isOverMenuBarText = next < 0 || GetLayer(state.Windows[next]) >= DialogLayer;
            if (!isMenuBarTextCopied && isOverMenuBarText)
            {
                count = CopyQuadRuns(
                    destination,
                    count,
                    MenuBarTextLayer);
                isMenuBarTextCopied = true;
            }

            if (next < 0)
            {
                return count;
            }

            count = CopyQuadRuns(
                destination,
                count,
                next);
            previous = next;
        }
    }

    private static int FindOrAddWindow(uint id, in UiWindowOptions options)
    {
        ref var state = ref State;
        for (var i = 0; i < state.Windows.Count; i++)
        {
            if (state.Windows[i].Id == id)
            {
                return i;
            }
        }

        var windowCount = state.Windows.Count - FixedWindowCount;
        var offset = FirstWindowOffset + (UiSizes.HeaderHeight * windowCount);
        state.TopOrder++;
        var window = new UiWindow
        {
            Id = id,
            Position = options.Position == Vector2.Zero ? new Vector2(offset) : options.Position,
            Order = state.TopOrder
        };
        window.WantedPosition = window.Position;
        window.HighestTop = window.Position.Y;
        if (!state.Windows.Add(window))
        {
            Checks.Fail("The Ui has {0} windows, as many as it can hold."u8, MaximumWindowCount);
            return -1;
        }

        return state.Windows.Count - 1;
    }

    private static Vector2 GetWindowSize(
        ref UiWindow window,
        in UiWindowOptions options,
        ReadOnlySpan<byte> label)
    {
        window.TitleWidth = WindowTitleLeft + MeasureText(label).X + GetTitleRight(window);
        window.IsFitted = options.Size == Vector2.Zero;
        var size = window.IsFitted ? GetFittedSize(window) : options.Size;
        if (window.IsCollapsed)
        {
            size.Y = UiSizes.HeaderHeight;
        }

        return new Vector2(Math.Max(size.X, MinimumWindowWidth), Math.Max(size.Y, UiSizes.HeaderHeight));
    }

    private static Vector2 GetFittedSize(in UiWindow window)
    {
        var scrollbarWidth = window.IsScrolling ? ScrollbarWidth : 0;
        var width = Math.Max(window.ContentSize.X + (WindowPadding * 2) + scrollbarWidth, window.TitleWidth);
        var height = UiSizes.HeaderHeight + window.ContentSize.Y + (WindowPadding * 2);
        var lowest = UiSizes.HeaderHeight + UiSizes.RowHeight + (WindowPadding * 2);
        var highest = Math.Max(Size.Y - State.LastDockSizes.Bottom - Math.Max(window.HighestTop, GetBarsBottom()) - ScreenMargin, lowest);
        return new Vector2(Math.Max(width, MinimumWindowWidth), Math.Min(height, highest));
    }

    private static bool Scroll(
        ref UiWindow window,
        in UiRectangle body,
        float padding)
    {
        ref var state = ref State;
        var visibleHeight = body.Size.Y - (padding * 2);
        var hiddenHeight = window.ContentSize.Y - visibleHeight;
        window.IsScrolling = hiddenHeight > 0;
        if (!window.IsScrolling)
        {
            window.Scroll = 0;
            return false;
        }

        if (window.Id == state.WindowUnderMouseId && state.WheelListBoxId == 0)
        {
            window.Scroll -= state.Wheel * LinesPerWheelNotch * UiTextStyles.LabelLineHeight;
        }

        var track = new UiRectangle
        {
            Position = new Vector2(body.Position.X + body.Size.X - ScrollbarWidth, body.Position.Y + ScrollbarThumbInset),
            Size = new Vector2(ScrollbarWidth, body.Size.Y - (ScrollbarThumbInset * 2))
        };
        var thumbHeight = Math.Max(track.Size.Y * visibleHeight / window.ContentSize.Y, MinimumScrollbarThumbHeight);
        var thumbTravel = Math.Max(track.Size.Y - thumbHeight, 1);
        _ = Press(
            GetId("#scrollbar"u8),
            track,
            out _,
            out var isHeld);
        if (isHeld)
        {
            var grabbed = (state.MousePosition.Y - track.Position.Y - (thumbHeight / 2)) / thumbTravel;
            window.Scroll = Math.Clamp(grabbed, 0, 1) * hiddenHeight;
        }

        window.Scroll = Math.Clamp(window.Scroll, 0, hiddenHeight);
        var thumb = new UiRectangle
        {
            Position = track.Position + new Vector2(ScrollbarThumbInset, window.Scroll / hiddenHeight * thumbTravel),
            Size = new Vector2(ScrollbarThumbWidth, thumbHeight)
        };
        AddRoundRectangle(thumb, ScrollbarThumbWidth / 2, UiColors.BorderStrong);
        return true;
    }

    private static void HandleTitle(
        ref UiWindow window,
        out bool isButtonHovered,
        out bool isFocused)
    {
        ref var state = ref State;
        if (Press(
            GetId("#arrow"u8),
            GetWindowButton(window),
            out isButtonHovered,
            out _))
        {
            window.IsCollapsed = !window.IsCollapsed;
        }

        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, UiSizes.HeaderHeight)
        };
        var id = GetId("#title"u8);
        _ = Press(
            id,
            title,
            out _,
            out var isMoving);
        var isKeyPressed = Focus(id, out isFocused);
        var isDoubleClicked = isMoving && !isButtonHovered && state.IsDoublePressed;
        if (isDoubleClicked || isKeyPressed)
        {
            window.IsCollapsed = !window.IsCollapsed;
        }

        if (isMoving && !state.IsPressed)
        {
            Move(ref window, state.MouseMovement);
        }
        else if (state.Keys.Id == id)
        {
            Move(ref window, state.Keys.Arrows * (state.Keys.IsShiftDown ? WindowShiftKeyStep : WindowKeyStep));
        }

        KeepInFreeArea(ref window);
        window.HighestTop = Math.Min(window.HighestTop, window.Position.Y);
    }

    private static void Move(ref UiWindow window, Vector2 movement)
    {
        if (movement != Vector2.Zero)
        {
            window.WantedPosition = window.Position + movement;
        }
    }

    private static void DrawTitle(
        in UiWindow window,
        ReadOnlySpan<byte> label,
        bool isButtonHovered,
        bool isFocused)
    {
        var frame = new UiRectangle
        {
            Position = window.Position - new Vector2(UiSizes.BorderWidth),
            Size = window.Size + new Vector2(UiSizes.BorderWidth * 2)
        };
        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, UiSizes.HeaderHeight)
        };
        var button = GetWindowButton(window);
        AddShadow(frame);
        AddBorderedRectangle(
            frame,
            UiSizes.RadiusLarge,
            window.IsCollapsed ? UiColors.BackgroundRaised : UiColors.BackgroundPanel,
            UiColors.BorderStrong);
        if (!window.IsCollapsed)
        {
            var titleOptions = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(WindowInnerRadius) };
            AddRectangle(title, UiColors.BackgroundRaised, titleOptions);
        }

        if (isButtonHovered)
        {
            AddRoundRectangle(button, UiSizes.RadiusSmall, UiColors.Divider);
        }

        AddCenteredIcon(
            button,
            window.IsCollapsed ? UiIcon.ChevronRight : UiIcon.ChevronDown,
            UiSizes.Chevron,
            isButtonHovered ? UiColors.Text : UiColors.TextMuted);
        var text = title with { Size = title.Size - new Vector2(window.IsClosable ? GetTitleRight(window) : 0, 0) };
        PushClip(text);
        AddText(window.Position + new Vector2(WindowTitleLeft, HeaderTextTop), label, UiColors.Text);
        PopClip();
        if (isFocused)
        {
            var corners = window.IsCollapsed ? UiCorners.CreateRound(WindowInnerRadius) : UiCorners.CreateRoundTop(WindowInnerRadius);
            AddFocusOutline(title, corners, UiColors.Accent);
        }
    }

    private static bool ShowCloseButton(
        uint id,
        in UiRectangle button,
        bool isHovered,
        bool isFocusStop)
    {
        var isFocused = false;
        var isKeyPressed = isFocusStop && Focus(id, out isFocused);
        if (isHovered)
        {
            AddRoundRectangle(button, UiSizes.RadiusSmall, UiColors.Divider);
        }

        AddCenteredIcon(
            button,
            UiIcon.Close,
            UiSizes.Chevron,
            isHovered ? UiColors.Text : UiColors.TextMuted);
        ShowTooltip(
            id,
            button,
            "Close"u8,
            isHovered,
            isFocused);
        if (isFocused)
        {
            AddFocusOutline(button, UiSizes.RadiusSmall, RowFocusOffset);
        }

        return isKeyPressed;
    }

    private static float GetTitleRight(in UiWindow window)
    {
        var menuWidth = window.HasDockMenu ? WindowButtonSize : 0;
        return window.IsClosable ? UiSizes.Space1 + menuWidth + WindowButtonSize + WindowButtonInset : UiSizes.Space1;
    }

    private static UiRectangle GetWindowButton(in UiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position + new Vector2(WindowButtonInset),
            Size = new Vector2(WindowButtonSize)
        };
    }

    private static UiRectangle GetCloseButton(in UiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position + new Vector2(window.Size.X - WindowButtonInset - WindowButtonSize, WindowButtonInset),
            Size = new Vector2(WindowButtonSize)
        };
    }

    private static UiRectangle GetWindowMenuButton(in UiWindow window)
    {
        var closeButton = GetCloseButton(window);
        return closeButton with
        {
            Position = closeButton.Position - new Vector2(WindowButtonSize, 0)
        };
    }

    private static void EndWindowQuads()
    {
        State.WindowIndex = -1;
        StartQuadRun(-1);
    }

    private static UiRectangle GetWindowRectangle(in UiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position,
            Size = window.Size
        };
    }
}
