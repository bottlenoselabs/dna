// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private static bool Focus(
        uint id,
        in UiRectangle rectangle,
        out bool isFocused)
    {
        ref var state = ref State;
        var isKeyPressed = Ui.Focus(id, out isFocused);
        if (isFocused && Ui.State.IsFocusMoved)
        {
            ScrollTo(ref state.Windows[state.WindowIndex], rectangle);
        }

        ref var item = ref GetLayout(ref state).LastItem;
        item.Rectangle = rectangle;
        item.Id = id;
        item.IsFocused = isFocused;
        return isKeyPressed;
    }

    private static void ScrollTo(ref StudioUiWindow window, in UiRectangle rectangle)
    {
        if (window.IsInFooter)
        {
            return;
        }

        var titleHeight = window.IsPopup || window.IsDocked ? 0 : Sizes.HeaderHeight;
        var padding = window.IsPopup ? window.Padding : WindowPadding;
        var top = window.Position.Y + titleHeight + padding;
        var bottom = window.Position.Y + window.Size.Y - window.FooterHeight - padding;
        var hiddenAbove = top - rectangle.Position.Y;
        var hiddenBelow = rectangle.Position.Y + rectangle.Size.Y - bottom;
        if (hiddenAbove > 0)
        {
            window.Scroll -= hiddenAbove;
            window.IsScrolledUp = true;
        }
        else if (hiddenBelow > 0)
        {
            window.Scroll += hiddenBelow;
        }
    }

    private static void AddFocusOutline(
        in UiRectangle rectangle,
        float radius,
        float offset)
    {
        AddFocusOutline(
            rectangle,
            radius,
            offset,
            Ui.Colors.Accent);
    }

    private static void AddFocusOutline(
        in UiRectangle rectangle,
        float radius,
        float offset,
        ColorSrgb color)
    {
        var outside = offset + Sizes.FocusWidth;
        var outline = new UiRectangle
        {
            Position = rectangle.Position - new Vector2(outside),
            Size = rectangle.Size + new Vector2(outside * 2)
        };
        AddFocusOutline(
            outline,
            UiCorners.CreateRound(radius + outside),
            color);
    }

    private static void AddFocusOutline(
        in UiRectangle outline,
        in UiCorners corners,
        ColorSrgb color)
    {
        var options = new UiRectangleOptions
        {
            Corners = corners,
            BorderWidth = Sizes.FocusWidth,
            BorderColor = color
        };
        Ui.AddRectangle(outline, color with { A = 0 }, options);
    }
}
