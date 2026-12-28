// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int DockPlaceCount = (int)EditorUiDock.Bottom + 1;
    private const float TabDragDistance = 4;
    private const float SideDropWidthShare = 1f / 4;
    private const float BottomDropHeightShare = 1f / 3;
    private const float DashLength = 6;
    private const float DashStep = 10;
    private const float DashWidth = 2;

    private static float DropMargin => Sizes.Space4;

    private static float DropGap => Sizes.Space2;

    private static void DragTab(
        ref EditorUiState state,
        ReadOnlySpan<byte> label,
        ref EditorUiDock dock)
    {
        ref var ui = ref Ui.State;
        var dragged = ui.MousePixels - ui.LastPressPixels;
        if (dragged.Length() <= TabDragDistance * Ui.Scale)
        {
            return;
        }

        var area = GetDropArea(ref state);
        var hasPlace = false;
        var place = EditorUiDock.None;
        for (var i = 0; i < DockPlaceCount; i++)
        {
            if (Ui.Contains(GetDropTarget((EditorUiDock)i, area), ui.MousePosition))
            {
                hasPlace = true;
                place = (EditorUiDock)i;
            }
        }

        if (!ui.IsReleased)
        {
            DrawDrag(
                ref state,
                area,
                Ui.GetLabel(label),
                hasPlace,
                place);
            return;
        }

        if (!hasPlace)
        {
            return;
        }

        dock = place;
        if (place == EditorUiDock.None)
        {
            state.DroppedWindowId = Ui.GetWindowId(label);
            state.DropPosition = ui.MousePosition - new Vector2(WindowTitleLeft, Sizes.HeaderHeight / 2);
        }
    }

    private static UiRectangle GetDropArea(ref EditorUiState state)
    {
        ref readonly var docks = ref state.LastDockSizes;
        var topLeft = new Vector2(docks.Left, GetBarsBottom()) + new Vector2(DropMargin);
        var bottomRight = Ui.Size - new Vector2(docks.Right, docks.Bottom) - new Vector2(DropMargin);
        return new UiRectangle
        {
            Position = topLeft,
            Size = Vector2.Max(bottomRight - topLeft, Vector2.Zero)
        };
    }

    private static UiRectangle GetDropTarget(EditorUiDock dock, in UiRectangle area)
    {
        var sideWidth = MathF.Floor(area.Size.X * SideDropWidthShare);
        var bottomHeight = MathF.Floor(area.Size.Y * BottomDropHeightShare);
        var sideHeight = Math.Max(area.Size.Y - bottomHeight - DropGap, 0);
        return dock switch
        {
            EditorUiDock.Left => new UiRectangle
            {
                Position = area.Position,
                Size = new Vector2(sideWidth, sideHeight)
            },
            EditorUiDock.Right => new UiRectangle
            {
                Position = area.Position + new Vector2(area.Size.X - sideWidth, 0),
                Size = new Vector2(sideWidth, sideHeight)
            },
            EditorUiDock.Bottom => new UiRectangle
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
        ref EditorUiState state,
        in UiRectangle area,
        ReadOnlySpan<byte> text,
        bool hasPlace,
        EditorUiDock place)
    {
        ref var ui = ref Ui.State;
        var screen = new UiRectangle { Size = Ui.Size };
        BeginTooltipLayer();
        Ui.AddClip(screen);
        for (var i = 0; i < DockPlaceCount; i++)
        {
            var dock = (EditorUiDock)i;
            DrawDropTarget(
                GetDropTarget(dock, area),
                GetPlaceName(dock),
                hasPlace && place == dock);
        }

        var chip = new UiRectangle
        {
            Position = ui.MousePosition + new Vector2(Sizes.Space3),
            Size = new Vector2(MathF.Ceiling(Ui.MeasureText(text).X) + (TooltipTextLeft * 2), TooltipHeight)
        };
        Ui.AddShadow(chip);
        AddBorderedRectangle(
            chip,
            Sizes.RadiusMedium,
            Ui.Colors.BackgroundRaised,
            Ui.Colors.BorderStrong);
        Ui.AddText(chip.Position + new Vector2(TooltipTextLeft, TooltipTextTop), text, Ui.Colors.Text);
        Ui.PopClip();
        Ui.EndLayer(default);
    }

    private static void DrawDropTarget(
        in UiRectangle target,
        ReadOnlySpan<byte> name,
        bool isLit)
    {
        AddRoundRectangle(target, Sizes.RadiusMedium, Ui.Colors.Scrim);
        if (isLit)
        {
            AddDashedOutline(target, Ui.Colors.Accent);
        }

        var textSize = new Vector2(Ui.MeasureText(name).X, UiTextStyles.LabelHeight);
        var middle = target.Position + ((target.Size - textSize) / 2);
        Ui.PushClip(target);
        Ui.AddText(
            new Vector2(MathF.Floor(middle.X), MathF.Floor(middle.Y)),
            name,
            isLit ? Ui.Colors.Text : Ui.Colors.TextMuted);
        Ui.PopClip();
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
        Ui.AddRectangle(dash, color);
    }

    private static void ShowDockMenu(
        uint id,
        in UiRectangle button,
        ref EditorUiDock dock,
        bool isClicked,
        bool isHovered)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (isClicked && state.OpenPopupId != id)
        {
            ui.FocusedId = id;
        }

        var isKeyPressed = Ui.Focus(id, out var isFocused);
        var isOpen = HandlePopup(
            id,
            isClicked || HandleListKeys(id, isKeyPressed),
            isHovered);
        if (isHovered || isOpen)
        {
            AddRoundRectangle(button, Sizes.RadiusSmall, Ui.Colors.Divider);
        }

        Ui.AddCenteredIcon(
            button,
            UiIcon.More,
            Sizes.Icon,
            isHovered || isOpen ? Ui.Colors.Text : Ui.Colors.TextMuted);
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
                AddFocusOutline(button, Sizes.RadiusSmall, RowFocusOffset);
            }

            return;
        }

        BeginPopup(id, button);
        BeginMenuItems(ref state);
        var current = dock;
        ShowPlaceItem(
            EditorUiDock.Left,
            current,
            ref dock);
        ShowPlaceItem(
            EditorUiDock.Right,
            current,
            ref dock);
        ShowPlaceItem(
            EditorUiDock.Bottom,
            current,
            ref dock);
        ShowPlaceItem(
            EditorUiDock.None,
            current,
            ref dock);
        EndMenuItems(ref state);
    }

    private static void ShowPlaceItem(
        EditorUiDock place,
        EditorUiDock current,
        ref EditorUiDock dock)
    {
        var options = new EditorUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = place == current
        };
        if (MenuItem(GetPlaceName(place), options))
        {
            dock = place;
        }
    }

    private static ReadOnlySpan<byte> GetPlaceName(EditorUiDock dock)
    {
        return dock switch
        {
            EditorUiDock.Left => "Dock Left"u8,
            EditorUiDock.Right => "Dock Right"u8,
            EditorUiDock.Bottom => "Dock Bottom"u8,
            _ => "Float"u8
        };
    }
}
