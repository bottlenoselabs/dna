// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumPanelDepth = 8;
    private const float PanelPadding = UiSizes.Space3;
    private const float PanelTitleLeft = UiSizes.Space3;
    private const float PanelArrowLeft = UiSizes.Space2;
    private const float PanelArrowSize = UiSizes.Chevron;
    private const float PanelArrowTop = (UiSizes.HeaderHeight - PanelArrowSize) / 2;
    private const float PanelTitleLeftAfterArrow = PanelArrowLeft + PanelArrowSize + UiSizes.Space2;

    public static bool BeginPanel(ReadOnlySpan<byte> title)
    {
        return BeginPanel(title, default);
    }

    public static bool BeginPanel(ReadOnlySpan<byte> title, in UiPanelOptions options)
    {
        ref var state = ref State;
        if (state.Panels.Count >= MaximumPanelDepth)
        {
            Checks.Fail("Ui.BeginPanel was called {0} times without Ui.EndPanel, more than it can hold."u8, MaximumPanelDepth);
            return false;
        }

        ref var layout = ref GetLayout(ref state);
        var text = GetLabel(title);
        var textWidth = MeasureText(text, UiTextStyle.PanelTitle).X;
        var titleLeft = options.IsCollapsible ? PanelTitleLeftAfterArrow : PanelTitleLeft;
        var width = Math.Max(layout.ContentWidth - layout.Indent, titleLeft + textWidth + UiSizes.Space1);
        if (!TryPlaceItem(new Vector2(width, UiSizes.HeaderHeight), out var header))
        {
            return false;
        }

        var isFocused = false;
        var isOpen = !options.IsCollapsible || TogglePanel(
            title,
            header,
            options,
            out isFocused);
        var radius = state.Panels.IsEmpty ? UiSizes.RadiusMedium : 0;
        ShowPanelHeader(
            header,
            text,
            titleLeft,
            radius,
            isOpen,
            options);
        if (isFocused)
        {
            AddFocusOutline(header, radius, RowFocusOffset);
        }

        layout.LastItem.BadgeLeft = titleLeft + textWidth + UiSizes.Space2;
        if (!isOpen)
        {
            return false;
        }

        var panel = new UiPanel
        {
            ContentRightOutside = layout.ContentMax.X,
            IsPadded = options.IsPadded
        };
        _ = state.Panels.Add(panel);
        layout.PanelCount++;
        if (options.IsPadded)
        {
            layout.Indent += PanelPadding;
            layout.ContentWidth -= PanelPadding;
            layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y + PanelPadding - layout.ItemSpacingY);
            layout.ContentMax = new Vector2(layout.Cursor.X, layout.ContentMax.Y);
        }

        return true;
    }

    public static void EndPanel()
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        if (layout.PanelCount == 0)
        {
            Checks.Fail("Ui.EndPanel was called without a Ui.BeginPanel that returned true."u8);
            return;
        }

        var panel = state.Panels[^1];
        state.Panels.RemoveAt(state.Panels.Count - 1);
        layout.PanelCount--;
        if (!panel.IsPadded)
        {
            return;
        }

        layout.Indent -= PanelPadding;
        layout.ContentWidth += PanelPadding;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.Cursor.Y + PanelPadding);
        var contentRight = Math.Max(panel.ContentRightOutside, layout.ContentMax.X + PanelPadding);
        layout.ContentMax = new Vector2(contentRight, Math.Max(layout.ContentMax.Y, layout.Cursor.Y - layout.ItemSpacingY));
    }

    private static bool TogglePanel(
        ReadOnlySpan<byte> title,
        in UiRectangle header,
        in UiPanelOptions options,
        out bool isFocused)
    {
        ref var state = ref State;
        var id = GetId(title);
        var isClicked = Press(
            id,
            header,
            out _,
            out _);
        isClicked |= Focus(id, header, out isFocused);
        var isOpen = IsPanelOpen(id, options);
        var isOpenedOrClosedWithArrows = state.Keys.Id == id && (isOpen ? state.Keys.Arrows.X < 0 : state.Keys.Arrows.X > 0);
        if (isClicked || isOpenedOrClosedWithArrows)
        {
            SetOpen(id, !isOpen);
            isOpen = IsPanelOpen(id, options);
        }

        return isOpen;
    }

    private static bool IsPanelOpen(uint id, in UiPanelOptions options)
    {
        return State.WidgetStates.TryGetValue(id, out var numbers) ? numbers.X != 0 : !options.IsCollapsedAtFirst;
    }

    private static void ShowPanelHeader(
        in UiRectangle header,
        ReadOnlySpan<byte> text,
        float titleLeft,
        float radius,
        bool isOpen,
        in UiPanelOptions options)
    {
        var rectangleOptions = new UiRectangleOptions
        {
            Corners = isOpen ? UiCorners.CreateRoundTop(radius) : UiCorners.CreateRound(radius)
        };
        AddRectangle(header, UiColors.BackgroundRaised, rectangleOptions);
        if (options.IsCollapsible)
        {
            var arrow = new UiRectangle
            {
                Position = header.Position + new Vector2(PanelArrowLeft, PanelArrowTop),
                Size = new Vector2(PanelArrowSize)
            };
            AddIcon(arrow, isOpen ? UiIcon.ChevronDown : UiIcon.ChevronRight, UiColors.TextMuted);
        }

        AddText(
            header.Position + new Vector2(titleLeft, HeaderTextTop),
            text,
            UiTextStyle.PanelTitle,
            UiColors.TextMuted);
    }

    private static void InitializePanels()
    {
        State.Panels = ArrayFixed.Create<UiPanel>(Memory.Allocator, MaximumPanelDepth);
    }

    private static void ShutdownPanels()
    {
        ref var state = ref State;
        state.Panels.Destroy();
        state.Panels = default;
    }

    private static void EndPanels(ref UiLayout layout)
    {
        if (layout.PanelCount == 0)
        {
            return;
        }

        Checks.Fail("Each Ui.BeginPanel that returned true needs a Ui.EndPanel before Ui.EndWindow."u8);
        ref var panels = ref State.Panels;
        while (layout.PanelCount > 0)
        {
            if (panels[^1].IsPadded)
            {
                layout.Indent -= PanelPadding;
                layout.ContentWidth += PanelPadding;
                layout.ContentMax = Vector2.Max(layout.ContentMax, new Vector2(panels[^1].ContentRightOutside, 0));
            }

            panels.RemoveAt(panels.Count - 1);
            layout.PanelCount--;
        }
    }
}
