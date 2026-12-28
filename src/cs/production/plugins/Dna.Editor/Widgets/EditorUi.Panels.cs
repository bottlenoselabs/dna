// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    internal const int MaximumPanelDepth = 8;

    private static float PanelPadding => Sizes.Space3;

    private static float PanelTitleLeft => Sizes.Space3;

    private static float PanelArrowLeft => Sizes.Space2;

    private static float PanelArrowSize => Sizes.Chevron;

    private static float PanelArrowTop => (Sizes.HeaderHeight - PanelArrowSize) / 2;

    private static float PanelTitleLeftAfterArrow => PanelArrowLeft + PanelArrowSize + Sizes.Space2;

    public static bool BeginPanel(ReadOnlySpan<byte> title)
    {
        return BeginPanel(title, default);
    }

    public static bool BeginPanel(ReadOnlySpan<byte> title, in EditorUiPanelOptions options)
    {
        ref var state = ref State;
        if (state.Panels.Count >= MaximumPanelDepth)
        {
            Checks.Fail("EditorUi.BeginPanel was called {0} times without EditorUi.EndPanel, more than it can hold."u8, MaximumPanelDepth);
            return false;
        }

        ref var layout = ref GetLayout(ref state);
        var text = Ui.GetLabel(title);
        var textWidth = Ui.MeasureText(text, UiTextStyle.PanelTitle).X;
        var titleLeft = options.IsCollapsible ? PanelTitleLeftAfterArrow : PanelTitleLeft;
        var width = Math.Max(layout.ContentWidth - layout.Indent, titleLeft + textWidth + Sizes.Space1);
        if (!TryPlaceItem(new Vector2(width, Sizes.HeaderHeight), out var header))
        {
            return false;
        }

        var isFocused = false;
        var isOpen = !options.IsCollapsible || TogglePanel(
            title,
            header,
            options,
            out isFocused);
        var radius = state.Panels.IsEmpty ? Sizes.RadiusMedium : 0;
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

        layout.LastItem.BadgeLeft = titleLeft + textWidth + Sizes.Space2;
        if (!isOpen)
        {
            return false;
        }

        var panel = new EditorUiPanel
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
            Checks.Fail("EditorUi.EndPanel was called without an EditorUi.BeginPanel that returned true."u8);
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
        in EditorUiPanelOptions options,
        out bool isFocused)
    {
        ref var ui = ref Ui.State;
        var id = Ui.GetId(title);
        var isClicked = Ui.Press(
            id,
            header,
            out _,
            out _);
        isClicked |= Focus(id, header, out isFocused);
        var isOpen = IsPanelOpen(id, options);
        var isOpenedOrClosedWithArrows = ui.Keys.Id == id && (isOpen ? ui.Keys.Arrows.X < 0 : ui.Keys.Arrows.X > 0);
        if (isClicked || isOpenedOrClosedWithArrows)
        {
            SetOpen(id, !isOpen);
            isOpen = IsPanelOpen(id, options);
        }

        return isOpen;
    }

    private static bool IsPanelOpen(uint id, in EditorUiPanelOptions options)
    {
        return Ui.TryGetWidgetNumbers(id, out var numbers) ? numbers.X != 0 : !options.IsCollapsedAtFirst;
    }

    private static void ShowPanelHeader(
        in UiRectangle header,
        ReadOnlySpan<byte> text,
        float titleLeft,
        float radius,
        bool isOpen,
        in EditorUiPanelOptions options)
    {
        var rectangleOptions = new UiRectangleOptions
        {
            Corners = isOpen ? UiCorners.CreateRoundTop(radius) : UiCorners.CreateRound(radius)
        };
        Ui.AddRectangle(header, Ui.Colors.BackgroundRaised, rectangleOptions);
        if (options.IsCollapsible)
        {
            var arrow = new UiRectangle
            {
                Position = header.Position + new Vector2(PanelArrowLeft, PanelArrowTop),
                Size = new Vector2(PanelArrowSize)
            };
            Ui.AddIcon(arrow, isOpen ? UiIcon.ChevronDown : UiIcon.ChevronRight, Ui.Colors.TextMuted);
        }

        Ui.AddText(
            header.Position + new Vector2(titleLeft, HeaderTextTop),
            text,
            UiTextStyle.PanelTitle,
            Ui.Colors.TextMuted);
    }

    private static void EndPanels(ref EditorUiLayout layout)
    {
        if (layout.PanelCount == 0)
        {
            return;
        }

        Checks.Fail("Each EditorUi.BeginPanel that returned true needs an EditorUi.EndPanel before EditorUi.EndWindow."u8);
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
