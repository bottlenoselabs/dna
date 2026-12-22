// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int DockPlaceCount = (int)UiDock.Bottom + 1;
    private const float TabDragDistance = 4;
    private const float DropMargin = UiSizes.Space4;
    private const float DropGap = UiSizes.Space2;
    private const float SideDropWidthShare = 1f / 4;
    private const float BottomDropHeightShare = 1f / 3;
    private const float DashLength = 6;
    private const float DashStep = 10;
    private const float DashWidth = 2;

    private static void DragTab(
        ref UiState state,
        ReadOnlySpan<byte> label,
        ref UiDock dock)
    {
        var dragged = state.MousePixels - state.LastPressPixels;
        if (dragged.Length() <= TabDragDistance * state.Scale)
        {
            return;
        }

        var area = GetDropArea(ref state);
        var hasPlace = false;
        var place = UiDock.None;
        for (var i = 0; i < DockPlaceCount; i++)
        {
            if (Contains(GetDropTarget((UiDock)i, area), state.MousePosition))
            {
                hasPlace = true;
                place = (UiDock)i;
            }
        }

        if (!state.IsReleased)
        {
            DrawDrag(
                ref state,
                area,
                GetLabel(label),
                hasPlace,
                place);
            return;
        }

        if (!hasPlace)
        {
            return;
        }

        dock = place;
        if (place == UiDock.None)
        {
            state.DroppedWindowId = GetWindowId(label);
            state.DropPosition = state.MousePosition - new Vector2(WindowTitleLeft, UiSizes.HeaderHeight / 2);
        }
    }

    private static UiRectangle GetDropArea(ref UiState state)
    {
        ref readonly var docks = ref state.LastDockSizes;
        var topLeft = new Vector2(docks.Left, GetBarsBottom()) + new Vector2(DropMargin);
        var bottomRight = Size - new Vector2(docks.Right, docks.Bottom) - new Vector2(DropMargin);
        return new UiRectangle
        {
            Position = topLeft,
            Size = Vector2.Max(bottomRight - topLeft, Vector2.Zero)
        };
    }

    private static UiRectangle GetDropTarget(UiDock dock, in UiRectangle area)
    {
        var sideWidth = MathF.Floor(area.Size.X * SideDropWidthShare);
        var bottomHeight = MathF.Floor(area.Size.Y * BottomDropHeightShare);
        var sideHeight = Math.Max(area.Size.Y - bottomHeight - DropGap, 0);
        return dock switch
        {
            UiDock.Left => new UiRectangle
            {
                Position = area.Position,
                Size = new Vector2(sideWidth, sideHeight)
            },
            UiDock.Right => new UiRectangle
            {
                Position = area.Position + new Vector2(area.Size.X - sideWidth, 0),
                Size = new Vector2(sideWidth, sideHeight)
            },
            UiDock.Bottom => new UiRectangle
            {
                Position = area.Position + new Vector2(0, area.Size.Y - bottomHeight),
                Size = new Vector2(area.Size.X, bottomHeight)
            },
            _ => new UiRectangle
            {
                Position = area.Position + new Vector2(sideWidth + DropGap, 0),
                Size = new Vector2(Math.Max(area.Size.X - ((sideWidth + DropGap) * 2), 0), sideHeight)
            }
        };
    }

    private static void DrawDrag(
        ref UiState state,
        in UiRectangle area,
        ReadOnlySpan<byte> text,
        bool hasPlace,
        UiDock place)
    {
        var screen = new UiRectangle { Size = Size };
        StartQuadRun(TooltipLayer);
        AddClip(screen);
        for (var i = 0; i < DockPlaceCount; i++)
        {
            var dock = (UiDock)i;
            DrawDropTarget(
                GetDropTarget(dock, area),
                GetPlaceName(dock),
                hasPlace && place == dock);
        }

        var chip = new UiRectangle
        {
            Position = state.MousePosition + new Vector2(UiSizes.Space3),
            Size = new Vector2(MathF.Ceiling(MeasureText(text).X) + (TooltipTextLeft * 2), TooltipHeight)
        };
        AddShadow(chip);
        AddBorderedRectangle(
            chip,
            UiSizes.RadiusMedium,
            UiColors.BackgroundRaised,
            UiColors.BorderStrong);
        AddText(chip.Position + new Vector2(TooltipTextLeft, TooltipTextTop), text, UiColors.Text);
        state.Clips.RemoveAt(state.Clips.Count - 1);
        StartQuadRun(state.WindowIndex);
    }

    private static void DrawDropTarget(
        in UiRectangle target,
        ReadOnlySpan<byte> name,
        bool isLit)
    {
        AddRoundRectangle(target, UiSizes.RadiusMedium, UiColors.Scrim);
        if (isLit)
        {
            AddDashedOutline(target, UiColors.Accent);
        }

        var textSize = new Vector2(MeasureText(name).X, UiTextStyles.LabelHeight);
        var middle = target.Position + ((target.Size - textSize) / 2);
        PushClip(target);
        AddText(
            new Vector2(MathF.Floor(middle.X), MathF.Floor(middle.Y)),
            name,
            isLit ? UiColors.Text : UiColors.TextMuted);
        PopClip();
    }

    private static void AddDashedOutline(in UiRectangle rectangle, Vector4 color)
    {
        var bottom = rectangle.Size.Y - DashWidth;
        var right = rectangle.Size.X - DashWidth;
        for (var x = 0f; x < rectangle.Size.X; x += DashStep)
        {
            var size = new Vector2(Math.Min(DashLength, rectangle.Size.X - x), DashWidth);
            AddDash(
                rectangle.Position + new Vector2(x, 0),
                size,
                color);
            AddDash(
                rectangle.Position + new Vector2(x, bottom),
                size,
                color);
        }

        for (var y = 0f; y < rectangle.Size.Y; y += DashStep)
        {
            var size = new Vector2(DashWidth, Math.Min(DashLength, rectangle.Size.Y - y));
            AddDash(
                rectangle.Position + new Vector2(0, y),
                size,
                color);
            AddDash(
                rectangle.Position + new Vector2(right, y),
                size,
                color);
        }
    }

    private static void AddDash(
        Vector2 position,
        Vector2 size,
        Vector4 color)
    {
        var dash = new UiRectangle
        {
            Position = position,
            Size = size
        };
        AddRectangle(dash, color);
    }

    private static void ShowDockMenu(
        uint id,
        in UiRectangle button,
        ref UiDock dock,
        bool isClicked,
        bool isHovered)
    {
        ref var state = ref State;
        if (isClicked && state.OpenPopupId != id)
        {
            state.FocusedId = id;
        }

        var isKeyPressed = Focus(id, out var isFocused);
        var isOpen = HandlePopup(
            id,
            isClicked || HandleListKeys(id, isKeyPressed),
            isHovered);
        if (isHovered || isOpen)
        {
            AddRoundRectangle(button, UiSizes.RadiusSmall, UiColors.Divider);
        }

        AddCenteredIcon(
            button,
            UiIcon.More,
            UiSizes.Icon,
            isHovered || isOpen ? UiColors.Text : UiColors.TextMuted);
        if (!isOpen)
        {
            ShowTooltip(
                id,
                button,
                "Move"u8,
                isHovered,
                isFocused);
            if (isFocused)
            {
                AddFocusOutline(button, UiSizes.RadiusSmall, RowFocusOffset);
            }

            return;
        }

        BeginPopup(id, button);
        BeginMenuItems(ref state);
        var current = dock;
        ShowPlaceItem(
            UiDock.Left,
            current,
            ref dock);
        ShowPlaceItem(
            UiDock.Right,
            current,
            ref dock);
        ShowPlaceItem(
            UiDock.Bottom,
            current,
            ref dock);
        ShowPlaceItem(
            UiDock.None,
            current,
            ref dock);
        EndMenuItems(ref state);
    }

    private static void ShowPlaceItem(
        UiDock place,
        UiDock current,
        ref UiDock dock)
    {
        var options = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = place == current
        };
        if (MenuItem(GetPlaceName(place), options))
        {
            dock = place;
        }
    }

    private static ReadOnlySpan<byte> GetPlaceName(UiDock dock)
    {
        return dock switch
        {
            UiDock.Left => "Dock Left"u8,
            UiDock.Right => "Dock Right"u8,
            UiDock.Bottom => "Dock Bottom"u8,
            _ => "Float"u8
        };
    }
}
