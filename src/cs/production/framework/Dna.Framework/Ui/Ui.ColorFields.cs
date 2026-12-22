// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float ColorFieldWidth = 120;
    private const float ColorSquareWidth = 200;
    private const float ColorSquareHeight = 128;
    private const float ColorThumbSize = 14;
    private const float ColorThumbRing = 12;
    private const float ColorThumbInside = 8;
    private const float ColorStep = 0.01f;
    private const float HueStep = 1f / 360;
    private const int CheckerColumnCount = 2;
    private const int CheckerRowCount = 4;

    private static float SwatchLeft => Sizes.Space1;

    private static float SwatchTop => (Sizes.RowHeight - Sizes.Icon) / 2;

    private static float SwatchValueLeft => SwatchLeft + Sizes.Icon + Sizes.Space2;

    public static bool ColorField(ReadOnlySpan<byte> label, ref Vector4 color)
    {
        return ColorField(
            label,
            ref color,
            default);
    }

    public static bool ColorField(
        ReadOnlySpan<byte> label,
        ref Vector4 color,
        in UiColorFieldOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || IsInPopup(ref state))
        {
            Checks.Fail("Ui.ColorField goes in a window, and not in a popover, a menu or a dropdown's list."u8);
            return false;
        }

        if (!TryPlaceLabeledControl(GetLabel(label), ColorFieldWidth, out var button))
        {
            return false;
        }

        var id = GetId(label);
        var isClicked = Press(
            id,
            button,
            out var isHovered,
            out var isHeld);
        var isKeyPressed = Focus(id, button, out var isFocused);
        DrawColorButton(
            button,
            color,
            options,
            isHovered || isHeld);
        if (isFocused)
        {
            AddFocusOutline(button, Sizes.RadiusMedium, ControlFocusOffset);
        }

        if (!OpenPopover(
            id,
            button,
            isClicked || isKeyPressed,
            isKeyPressed))
        {
            return false;
        }

        var isChanged = ShowColorPicker(
            ref state,
            id,
            ref color,
            options);
        EndPopup();
        return isChanged;
    }

    private static bool ShowColorPicker(
        ref UiState state,
        uint id,
        ref Vector4 color,
        in UiColorFieldOptions options)
    {
        var oldColor = color;
        var isPicked = state.PickedColorId == id && UiColorFunctions.FromHueSaturationBrightness(state.PickedColor, color.W) == UiColorFunctions.Round(color);
        if (!isPicked)
        {
            state.PickedColorId = id;
            state.PickedColor = UiColorFunctions.ToHueSaturationBrightness(color);
        }

        var isMoved = PickInSquare(ref state);
        isMoved |= PickHue(ref state);
        if (isMoved)
        {
            color = UiColorFunctions.FromHueSaturationBrightness(state.PickedColor, color.W);
        }

        if (options.HasOpacity && Slider("Opacity"u8, ref color.W, 0, 1))
        {
            color = UiColorFunctions.Round(color);
        }

        EditHex(
            ref state,
            ref color,
            options);
        return color != oldColor;
    }

    private static bool PickInSquare(ref UiState state)
    {
        var width = Math.Max(state.PopupLayout.ContentWidth, ColorSquareWidth);
        if (!TryPlaceItem(new Vector2(width, ColorSquareHeight), out var square))
        {
            return false;
        }

        var id = GetId("Color"u8);
        _ = Press(
            id,
            square,
            out _,
            out var isHeld);
        _ = Focus(id, square, out var isFocused);
        ref var picked = ref state.PickedColor;
        var old = picked;
        if (isHeld)
        {
            var share = GetShareUnderMouse(ref state, square);
            picked.Y = share.X;
            picked.Z = 1 - share.Y;
        }
        else if (state.Keys.Id == id)
        {
            var step = ColorStep * (state.Keys.IsShiftDown ? SliderStepsWithShift : 1);
            picked.Y = Math.Clamp(picked.Y + (state.Keys.Arrows.X * step), 0, 1);
            picked.Z = Math.Clamp(picked.Z - (state.Keys.Arrows.Y * step), 0, 1);
        }

        DrawGradient(square, UiQuadKind.ColorSquare, picked.X);
        DrawColorThumb(
            square,
            new Vector2(picked.Y, 1 - picked.Z),
            UiColorFunctions.FromHueSaturationBrightness(picked, 1),
            isFocused);
        return picked != old;
    }

    private static bool PickHue(ref UiState state)
    {
        if (!TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, Sizes.RowHeight), out var row))
        {
            return false;
        }

        var strip = new UiRectangle
        {
            Position = row.Position + new Vector2(0, (Sizes.RowHeight - ColorThumbSize) / 2),
            Size = new Vector2(row.Size.X, ColorThumbSize)
        };
        var id = GetId("Hue"u8);
        _ = Press(
            id,
            strip,
            out _,
            out var isHeld);
        _ = Focus(id, strip, out var isFocused);
        ref var hue = ref state.PickedColor.X;
        var old = hue;
        if (isHeld)
        {
            hue = GetShareUnderMouse(ref state, strip).X;
        }
        else if (state.Keys.Id == id)
        {
            hue = MoveWithKeys(
                state.Keys,
                hue,
                HueStep,
                0,
                1);
        }

        DrawGradient(strip, UiQuadKind.HueStrip, 0);
        DrawColorThumb(
            strip,
            new Vector2(hue, 0),
            UiColorFunctions.FromHueSaturationBrightness(new Vector3(hue, 1, 1), 1),
            isFocused);
        return hue != old;
    }

    private static void EditHex(
        ref UiState state,
        ref Vector4 color,
        in UiColorFieldOptions options)
    {
        if (!TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, Sizes.RowHeight), out var field))
        {
            return;
        }

        var id = GetId("Hex"u8);
        var isOwner = OwnNumberText(
            ref state,
            id,
            field,
            out var isNew);
        if (!isOwner || isNew)
        {
            UiColorFunctions.WriteHex(
                ref isOwner ? ref state.NumberText : ref state.ShownText,
                color,
                options.HasOpacity);
        }

        if (isNew)
        {
            SelectNewNumberText(ref state, id);
        }

        var isTyped = EditTextBox(
            id,
            field,
            GetTextArea(field, UiIcon.None),
            ref isOwner ? ref state.NumberText : ref state.ShownText,
            default,
            out var isFocused);
        if (!isOwner)
        {
            return;
        }

        if (isTyped)
        {
            _ = UiColorFunctions.TryReadHex(state.NumberText.AsUtf8(), options.HasOpacity, ref color);
        }

        if (!isFocused)
        {
            state.NumberTextId = 0;
        }
    }

    private static Vector2 GetShareUnderMouse(ref UiState state, in UiRectangle area)
    {
        var travel = Vector2.Max(area.Size - new Vector2(ColorThumbSize), Vector2.One);
        var share = (state.MousePosition - area.Position - new Vector2(ColorThumbSize / 2)) / travel;
        return Vector2.Clamp(share, Vector2.Zero, Vector2.One);
    }

    private static void DrawGradient(
        in UiRectangle rectangle,
        UiQuadKind kind,
        float hue)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var quad = ref AddQuad(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        quad.CornerRadii = new Vector4(Sizes.RadiusSmall * state.Scale);
        quad.Color = new Vector4(0, 0, 0, hue);
        quad.BorderWidth = ColorThumbSize / 2 * state.Scale;
        quad.Kind = kind;
    }

    private static void DrawColorThumb(
        in UiRectangle area,
        Vector2 share,
        Vector4 color,
        bool isFocused)
    {
        var travel = Vector2.Max(area.Size - new Vector2(ColorThumbSize), Vector2.Zero);
        var thumb = new UiRectangle
        {
            Position = area.Position + (travel * share),
            Size = new Vector2(ColorThumbSize)
        };
        DrawColorDisc(thumb, ColorThumbSize, isFocused ? Colors.Accent : Colors.BackgroundViewport);
        DrawColorDisc(thumb, ColorThumbRing, Colors.Text);
        DrawColorDisc(thumb, ColorThumbInside, color);
    }

    private static void DrawColorDisc(
        in UiRectangle thumb,
        float size,
        Vector4 color)
    {
        var disc = new UiRectangle
        {
            Position = thumb.Position + ((thumb.Size - new Vector2(size)) / 2),
            Size = new Vector2(size)
        };
        AddRoundRectangle(disc, size / 2, color);
    }

    private static void DrawColorButton(
        in UiRectangle button,
        Vector4 color,
        in UiColorFieldOptions options,
        bool isLit)
    {
        AddBorderedRectangle(
            button,
            Sizes.RadiusMedium,
            isLit ? Colors.Divider : Colors.BackgroundRaised,
            Colors.BorderStrong);
        var swatch = new UiRectangle
        {
            Position = button.Position + new Vector2(SwatchLeft, SwatchTop),
            Size = new Vector2(Sizes.Icon)
        };
        AddRoundRectangle(swatch, Sizes.RadiusSmall, color with { W = 1 });
        if (options.HasOpacity)
        {
            DrawOpacity(swatch, color);
        }

        AddBorderedRectangle(
            swatch,
            Sizes.RadiusSmall,
            default,
            Colors.BorderStrong);
        ref var state = ref State;
        UiColorFunctions.WriteHex(ref state.ShownText, color, options.HasOpacity);
        var top = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        AddText(
            button.Position + new Vector2(SwatchValueLeft, top),
            state.ShownText.AsUtf8(),
            UiTextStyle.Value,
            Colors.Text);
    }

    private static void DrawOpacity(in UiRectangle swatch, Vector4 color)
    {
        var half = new UiRectangle
        {
            Position = swatch.Position + new Vector2(swatch.Size.X / 2, 0),
            Size = new Vector2(swatch.Size.X / 2, swatch.Size.Y)
        };
        var cellSize = half.Size / new Vector2(CheckerColumnCount, CheckerRowCount);
        for (var i = 0; i < CheckerColumnCount * CheckerRowCount; i++)
        {
            var column = i % CheckerColumnCount;
            var row = i / CheckerColumnCount;
            var cell = new UiRectangle
            {
                Position = half.Position + (cellSize * new Vector2(column, row)),
                Size = cellSize
            };
            AddRectangle(cell, (column + row) % 2 == 0 ? Colors.Text : Colors.TextMuted);
        }

        AddRectangle(half, color);
    }
}
