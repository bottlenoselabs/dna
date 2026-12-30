// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    internal const int MaximumWindowCount = 32;
    internal const int FixedWindowCount = 5;

    private const float WindowButtonSize = 20;
    private const float MinimumWindowWidth = 32;
    private const float LinesPerWheelNotch = 3;

    private static float WindowPadding => Sizes.Space3;

    private static float WindowInnerRadius => Sizes.RadiusLarge - Sizes.BorderWidth;

    private static float WindowButtonInset => (Sizes.HeaderHeight - WindowButtonSize) / 2;

    private static float WindowTitleLeft => WindowButtonInset + WindowButtonSize + Sizes.Space1;

    private static float FirstWindowOffset => Sizes.Space4;

    private static float ScreenMargin => Sizes.Space4;

    private static float ScrollbarWidth => Sizes.Space2;

    private static float ScrollbarThumbWidth => Sizes.Space1;

    private static float ScrollbarThumbInset => (ScrollbarWidth - ScrollbarThumbWidth) / 2;

    private static float MinimumScrollbarThumbHeight => Sizes.Space2;

    private static float WindowKeyStep => Sizes.Space2;

    private static float WindowShiftKeyStep => Sizes.Space2 * 4;

    public static bool BeginWindow(StringSpan title, in StudioUiWindowOptions options)
    {
        var isOpen = true;
        var dock = StudioUiDock.None;
        return BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            false,
            false);
    }

    public static bool BeginWindow(
        StringSpan title,
        ref bool isOpen,
        in StudioUiWindowOptions options)
    {
        var dock = StudioUiDock.None;
        return isOpen && BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            true,
            false);
    }

    public static bool BeginWindow(
        StringSpan title,
        ref bool isOpen,
        ref StudioUiDock dock,
        in StudioUiWindowOptions options)
    {
        return isOpen && BeginWindow(
            title,
            ref isOpen,
            ref dock,
            options,
            true,
            true);
    }

    public static Vector2 GetWindowPosition(StringSpan title)
    {
        ref var state = ref State;
        var id = Ui.GetWindowId(title);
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
        StringSpan title,
        ref bool isOpen,
        ref StudioUiDock dock,
        in StudioUiWindowOptions options,
        bool isClosable,
        bool hasDockMenu)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("StudioUi.BeginWindow was called again before StudioUi.EndWindow: windows can't be inside each other."u8);
            return false;
        }

        var id = Ui.GetId(title);
        if (state.MovedWindowId == id)
        {
            return false;
        }

        if (dock != StudioUiDock.None && GetDockBody(ref state, dock).Size == Vector2.Zero)
        {
            Checks.Fail("StudioUi.BeginWindow has a dock that StudioUi.BeginDock wasn't called for in this frame."u8);
            return false;
        }

        var index = FindOrAddWindow(id, options);
        if (index < 0)
        {
            return false;
        }

        ref var window = ref state.Windows[index];
        var wasDocked = window.IsDocked;
        window.IsDocked = dock != StudioUiDock.None || options.IsFilling;
        var isUnmeasured = window.LastFrame == 0 || wasDocked;
        window.IsHidden = isUnmeasured && options.Size == Vector2.Zero && !window.IsDocked;
        window.IsClosable = isClosable;
        window.HasDockMenu = hasDockMenu;
        if (!window.IsDocked)
        {
            StartFloating(ref window, wasDocked);
        }

        window.LastFrame = ui.FrameCount;
        window.IsFollowingEnd = options.IsFollowingEnd;
        window.IsInFooter = false;
        BeginWindowLayer(index, window.IsDocked ? UiLayerLevel.DockedWindow : UiLayerLevel.Window);
        if (window.IsDocked)
        {
            BeginDockedWindow(ref window, options.IsFilling ? GetFreeArea() : GetDockBody(ref state, dock));
        }
        else if (!BeginFloatingWindow(
            ref window,
            Ui.GetLabel(title),
            ref isOpen,
            ref dock,
            options))
        {
            EndWindowLayer();
            return false;
        }

        var titleHeight = window.IsDocked ? 0 : Sizes.HeaderHeight;
        var body = new UiRectangle
        {
            Position = window.Position + new Vector2(0, titleHeight),
            Size = new Vector2(window.Size.X, Math.Max(window.Size.Y - titleHeight - window.FooterHeight, 0))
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

        Ui.PushClip(body);
        BeginLayout(
            body.Position + new Vector2(WindowPadding, WindowPadding - window.Scroll),
            contentWidth,
            ItemSpacingY);
        return true;
    }

    private static bool BeginFloatingWindow(
        ref StudioUiWindow window,
        StringSpan label,
        ref bool isOpen,
        ref StudioUiDock dock,
        in StudioUiWindowOptions options)
    {
        window.Size = GetWindowSize(ref window, options, label);
        var isCloseHovered = false;
        var closeId = Ui.GetId("#close"u8);
        var isClosed = window.IsClosable && Ui.Press(
            closeId,
            GetCloseButton(window),
            out isCloseHovered,
            out _);
        var isMenuHovered = false;
        var menuId = Ui.GetId("#move"u8);
        var menuButton = GetWindowMenuButton(window);
        var isMenuClicked = window.HasDockMenu && Ui.Press(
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

    private static void StartFloating(ref StudioUiWindow window, bool wasDocked)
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
            Checks.Fail("StudioUi.EndWindow was called without an StudioUi.BeginWindow that returned true."u8);
            return;
        }

        ref var window = ref state.Windows[state.WindowIndex];
        if (window.IsPopup)
        {
            Checks.Fail("StudioUi.EndWindow was called before StudioUi.EndDropdown."u8);
            return;
        }

        if (window.IsMenuBar)
        {
            Checks.Fail("StudioUi.EndWindow was called without an StudioUi.BeginWindow that returned true: the menu bar ends with StudioUi.EndMenuBar."u8);
            return;
        }

        if (window.IsToolbar)
        {
            Checks.Fail("StudioUi.EndWindow was called without an StudioUi.BeginWindow that returned true: the toolbar ends with StudioUi.EndToolbar."u8);
            return;
        }

        if (window.IsDialog)
        {
            Checks.Fail("StudioUi.EndWindow was called without an StudioUi.BeginWindow that returned true: a dialog ends with StudioUi.EndDialog."u8);
            return;
        }

        if (window.IsDock)
        {
            Checks.Fail("StudioUi.EndWindow was called without an StudioUi.BeginWindow that returned true: a dock ends with StudioUi.EndDock."u8);
            return;
        }

        state.IsReadOnly = false;
        var contentSize = EndLayout();
        if (window.IsInFooter)
        {
            window.FooterHeight = Sizes.BorderWidth + contentSize.Y + (WindowPadding * 2);
            var scrollbarWidth = window.IsScrolling ? ScrollbarWidth : 0;
            window.ContentSize.X = Math.Max(window.ContentSize.X, contentSize.X - scrollbarWidth);
        }
        else
        {
            window.FooterHeight = 0;
            window.ContentSize = contentSize;
        }

        if (window.IsFitted)
        {
            window.Size = GetFittedSize(window);
        }

        Ui.PopClip();
        EndWindowLayer();
    }

    public static void WindowFooter()
    {
        ref var state = ref State;
        if (state.WindowIndex < FixedWindowCount || state.Windows[state.WindowIndex].IsDock || state.Windows[state.WindowIndex].IsInFooter)
        {
            Checks.Fail("StudioUi.WindowFooter goes once between an StudioUi.BeginWindow that returned true and StudioUi.EndWindow."u8);
            return;
        }

        ref var window = ref state.Windows[state.WindowIndex];
        window.ContentSize = EndLayout();
        window.IsInFooter = true;
        Ui.PopClip();
        var titleHeight = window.IsDocked ? 0 : Sizes.HeaderHeight;
        var top = Math.Max(window.Size.Y - window.FooterHeight, titleHeight);
        var footer = new UiRectangle
        {
            Position = window.Position + new Vector2(0, top),
            Size = new Vector2(window.Size.X, Math.Max(window.Size.Y - top, 0))
        };
        Ui.PushClip(footer);
        Ui.AddRectangle(footer with { Size = new Vector2(footer.Size.X, Sizes.BorderWidth) }, Ui.Colors.Divider);
        BeginLayout(
            footer.Position + new Vector2(WindowPadding, Sizes.BorderWidth + WindowPadding),
            window.Size.X - (WindowPadding * 2),
            Sizes.Space2);
    }

    public static void ScrollToEnd()
    {
        ref var state = ref State;
        if (state.WindowIndex < FixedWindowCount || !state.Windows[state.WindowIndex].IsFollowingEnd)
        {
            Checks.Fail("StudioUi.ScrollToEnd goes in a window that has IsFollowingEnd."u8);
            return;
        }

        state.Windows[state.WindowIndex].IsScrolledUp = false;
    }

    private static int FindOrAddWindow(uint id, in StudioUiWindowOptions options)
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
        var offset = FirstWindowOffset + (Sizes.HeaderHeight * windowCount);
        var window = new StudioUiWindow
        {
            Id = id,
            Position = options.Position == Vector2.Zero ? new Vector2(offset) : options.Position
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
        ref StudioUiWindow window,
        in StudioUiWindowOptions options,
        StringSpan label)
    {
        window.TitleWidth = WindowTitleLeft + Ui.MeasureText(label).X + GetTitleRight(window);
        window.IsFitted = options.Size == Vector2.Zero;
        var size = window.IsFitted ? GetFittedSize(window) : options.Size;
        if (window.IsCollapsed)
        {
            size.Y = Sizes.HeaderHeight;
        }

        return new Vector2(Math.Max(size.X, MinimumWindowWidth), Math.Max(size.Y, Sizes.HeaderHeight));
    }

    private static Vector2 GetFittedSize(in StudioUiWindow window)
    {
        var scrollbarWidth = window.IsScrolling ? ScrollbarWidth : 0;
        var width = Math.Max(window.ContentSize.X + (WindowPadding * 2) + scrollbarWidth, window.TitleWidth);
        var height = Sizes.HeaderHeight + window.ContentSize.Y + (WindowPadding * 2) + window.FooterHeight;
        var lowest = Sizes.HeaderHeight + Sizes.RowHeight + (WindowPadding * 2);
        var highest = Math.Max(Ui.Size.Y - State.LastDockSizes.Bottom - Math.Max(window.HighestTop, GetBarsBottom()) - ScreenMargin, lowest);
        return new Vector2(Math.Max(width, MinimumWindowWidth), Math.Min(height, highest));
    }

    private static bool Scroll(
        ref StudioUiWindow window,
        in UiRectangle body,
        float padding)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var visibleHeight = body.Size.Y - (padding * 2);
        var hiddenHeight = window.ContentSize.Y - visibleHeight;
        window.IsScrolling = hiddenHeight > 0 && visibleHeight > 0;
        if (!window.IsScrolling)
        {
            window.Scroll = 0;
            window.IsScrolledUp = false;
            return false;
        }

        if (window.IsFollowingEnd && !window.IsScrolledUp)
        {
            window.Scroll = hiddenHeight;
        }

        if (window.Id == ui.LayerUnderMouseId && state.WheelListBoxId == 0)
        {
            window.Scroll -= ui.Wheel * LinesPerWheelNotch * UiTextStyles.LabelLineHeight;
        }

        var track = new UiRectangle
        {
            Position = new Vector2(body.Position.X + body.Size.X - ScrollbarWidth, body.Position.Y + ScrollbarThumbInset),
            Size = new Vector2(ScrollbarWidth, body.Size.Y - (ScrollbarThumbInset * 2))
        };
        var thumbHeight = Math.Max(track.Size.Y * visibleHeight / window.ContentSize.Y, MinimumScrollbarThumbHeight);
        var thumbTravel = Math.Max(track.Size.Y - thumbHeight, 1);
        _ = Ui.Press(
            Ui.GetId("#scrollbar"u8),
            track,
            out _,
            out var isHeld);
        if (isHeld)
        {
            var grabbed = (ui.MousePosition.Y - track.Position.Y - (thumbHeight / 2)) / thumbTravel;
            window.Scroll = Math.Clamp(grabbed, 0, 1) * hiddenHeight;
        }

        window.Scroll = Math.Clamp(window.Scroll, 0, hiddenHeight);
        window.IsScrolledUp = window.Scroll < hiddenHeight;
        var thumb = new UiRectangle
        {
            Position = track.Position + new Vector2(ScrollbarThumbInset, window.Scroll / hiddenHeight * thumbTravel),
            Size = new Vector2(ScrollbarThumbWidth, thumbHeight)
        };
        AddRoundRectangle(thumb, ScrollbarThumbWidth / 2, Ui.Colors.BorderStrong);
        return true;
    }

    private static void HandleTitle(
        ref StudioUiWindow window,
        out bool isButtonHovered,
        out bool isFocused)
    {
        ref var ui = ref Ui.State;
        if (Ui.Press(
            Ui.GetId("#arrow"u8),
            GetWindowButton(window),
            out isButtonHovered,
            out _))
        {
            window.IsCollapsed = !window.IsCollapsed;
        }

        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, Sizes.HeaderHeight)
        };
        var id = Ui.GetId("#title"u8);
        _ = Ui.Press(
            id,
            title,
            out _,
            out var isMoving);
        var isKeyPressed = Ui.Focus(id, out isFocused);
        var isDoubleClicked = isMoving && !isButtonHovered && ui.IsDoublePressed;
        if (isDoubleClicked || isKeyPressed)
        {
            window.IsCollapsed = !window.IsCollapsed;
        }

        if (isMoving && !ui.IsPressed)
        {
            Move(ref window, ui.MouseMovement);
        }
        else if (ui.Keys.Id == id)
        {
            Move(ref window, ui.Keys.Arrows * (ui.Keys.IsShiftDown ? WindowShiftKeyStep : WindowKeyStep));
        }

        KeepInFreeArea(ref window);
        window.HighestTop = Math.Min(window.HighestTop, window.Position.Y);
    }

    private static void Move(ref StudioUiWindow window, Vector2 movement)
    {
        if (movement != Vector2.Zero)
        {
            window.WantedPosition = window.Position + movement;
        }
    }

    private static void DrawTitle(
        in StudioUiWindow window,
        StringSpan label,
        bool isButtonHovered,
        bool isFocused)
    {
        var frame = new UiRectangle
        {
            Position = window.Position - new Vector2(Sizes.BorderWidth),
            Size = window.Size + new Vector2(Sizes.BorderWidth * 2)
        };
        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, Sizes.HeaderHeight)
        };
        var button = GetWindowButton(window);
        Ui.AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusLarge,
            window.IsCollapsed ? Ui.Colors.BackgroundRaised : Ui.Colors.BackgroundPanel,
            Ui.Colors.BorderStrong);
        if (!window.IsCollapsed)
        {
            var titleOptions = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(WindowInnerRadius) };
            Ui.AddRectangle(title, Ui.Colors.BackgroundRaised, titleOptions);
        }

        if (isButtonHovered)
        {
            AddRoundRectangle(button, Sizes.RadiusSmall, Ui.Colors.Divider);
        }

        Ui.AddCenteredIcon(
            button,
            window.IsCollapsed ? UiIcon.ChevronRight : UiIcon.ChevronDown,
            Sizes.Chevron,
            isButtonHovered ? Ui.Colors.Text : Ui.Colors.TextMuted);
        var text = title with { Size = title.Size - new Vector2(window.IsClosable ? GetTitleRight(window) : 0, 0) };
        Ui.PushClip(text);
        Ui.AddText(window.Position + new Vector2(WindowTitleLeft, HeaderTextTop), label, Ui.Colors.Text);
        Ui.PopClip();
        if (isFocused)
        {
            var corners = window.IsCollapsed ? UiCorners.CreateRound(WindowInnerRadius) : UiCorners.CreateRoundTop(WindowInnerRadius);
            AddFocusOutline(title, corners, Ui.Colors.Accent);
        }
    }

    private static bool ShowCloseButton(
        uint id,
        in UiRectangle button,
        bool isHovered,
        bool isFocusStop)
    {
        var isFocused = false;
        var isKeyPressed = isFocusStop && Ui.Focus(id, out isFocused);
        if (isHovered)
        {
            AddRoundRectangle(button, Sizes.RadiusSmall, Ui.Colors.Divider);
        }

        Ui.AddCenteredIcon(
            button,
            UiIcon.Close,
            Sizes.Chevron,
            isHovered ? Ui.Colors.Text : Ui.Colors.TextMuted);
        ShowTooltip(
            id,
            button,
            "Close"u8,
            isHovered,
            isFocused);
        if (isFocused)
        {
            AddFocusOutline(button, Sizes.RadiusSmall, RowFocusOffset);
        }

        return isKeyPressed;
    }

    private static float GetTitleRight(in StudioUiWindow window)
    {
        var menuWidth = window.HasDockMenu ? WindowButtonSize : 0;
        return window.IsClosable ? Sizes.Space1 + menuWidth + WindowButtonSize + WindowButtonInset : Sizes.Space1;
    }

    private static UiRectangle GetWindowButton(in StudioUiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position + new Vector2(WindowButtonInset),
            Size = new Vector2(WindowButtonSize)
        };
    }

    private static UiRectangle GetCloseButton(in StudioUiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position + new Vector2(window.Size.X - WindowButtonInset - WindowButtonSize, WindowButtonInset),
            Size = new Vector2(WindowButtonSize)
        };
    }

    private static UiRectangle GetWindowMenuButton(in StudioUiWindow window)
    {
        var closeButton = GetCloseButton(window);
        return closeButton with
        {
            Position = closeButton.Position - new Vector2(WindowButtonSize, 0)
        };
    }

    private static void BeginWindowLayer(int index, UiLayerLevel level)
    {
        ref var state = ref State;
        ref readonly var window = ref state.Windows[index];
        var options = new UiLayerOptions
        {
            Level = level,
            IsHidden = window.IsHidden,
            IsModal = window.IsDialog,
            IsCancellable = window.IsDialog || window.IsPopup
        };
        state.WindowIndex = index;
        Ui.BeginLayer(window.Id, options);
    }

    private static void EndWindowLayer()
    {
        ref var state = ref State;
        Ui.EndLayer(GetWindowRectangle(state.Windows[state.WindowIndex]));
        state.WindowIndex = -1;
    }

    private static UiRectangle GetWindowRectangle(in StudioUiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position,
            Size = window.Size
        };
    }
}
