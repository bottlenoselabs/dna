// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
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

    public static bool ColorField(StringSpan label, ref ColorSrgb color)
    {
        return ColorField(
            label,
            ref color,
            default);
    }

    public static bool ColorField(
        StringSpan label,
        ref ColorSrgb color,
        in StudioUiColorFieldOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0 || IsInPopup(ref state))
        {
            Checks.Fail("StudioUi.ColorField goes in a window, and not in a popover, a menu or a dropdown's list."u8);
            return false;
        }

        if (!TryPlaceLabeledControl(Ui.GetLabel(label), ColorFieldWidth, out var button))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isClicked = PressControl(
            id,
            button,
            out var isHovered,
            out var isHeld);
        var isKeyPressed = FocusControl(id, button, out var isFocused);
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
        ref StudioUiState state,
        uint id,
        ref ColorSrgb color,
        in StudioUiColorFieldOptions options)
    {
        var oldColor = color;
        var isPicked = state.PickedColorId == id && StudioUiColorFunctions.FromHueSaturationBrightness(state.PickedColor, color.A) == color;
        if (!isPicked)
        {
            state.PickedColorId = id;
            state.PickedColor = StudioUiColorFunctions.ToHueSaturationBrightness(color);
        }

        var isMoved = PickInSquare(ref state);
        isMoved |= PickHue(ref state);
        if (isMoved)
        {
            color = StudioUiColorFunctions.FromHueSaturationBrightness(state.PickedColor, color.A);
        }

        var opacity = color.Opacity;
        if (options.HasOpacity && Slider("Opacity"u8, ref opacity, 0, 1))
        {
            color = color.WithOpacity(opacity);
        }

        EditHex(
            ref state,
            ref color,
            options);
        return color != oldColor;
    }

    private static bool PickInSquare(ref StudioUiState state)
    {
        ref var ui = ref Ui.State;
        var width = Math.Max(state.PopupLayout.ContentWidth, ColorSquareWidth);
        if (!TryPlaceItem(new Vector2(width, ColorSquareHeight), out var square))
        {
            return false;
        }

        var id = Ui.GetId("Color"u8);
        _ = PressControl(
            id,
            square,
            out _,
            out var isHeld);
        _ = FocusControl(id, square, out var isFocused);
        ref var picked = ref state.PickedColor;
        var old = picked;
        if (isHeld)
        {
            var share = GetShareUnderMouse(ref state, square);
            picked.Y = share.X;
            picked.Z = 1 - share.Y;
        }
        else if (ui.Keys.Id == id)
        {
            var step = ColorStep * (ui.Keys.IsShiftDown ? SliderStepsWithShift : 1);
            picked.Y = Math.Clamp(picked.Y + (ui.Keys.Arrows.X * step), 0, 1);
            picked.Z = Math.Clamp(picked.Z - (ui.Keys.Arrows.Y * step), 0, 1);
        }

        Ui.AddColorSquare(square, picked.X, ColorThumbSize / 2);
        DrawColorThumb(
            square,
            new Vector2(picked.Y, 1 - picked.Z),
            StudioUiColorFunctions.FromHueSaturationBrightness(picked, byte.MaxValue),
            isFocused);
        return picked != old;
    }

    private static bool PickHue(ref StudioUiState state)
    {
        ref var ui = ref Ui.State;
        if (!TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, Sizes.RowHeight), out var row))
        {
            return false;
        }

        var strip = new UiRectangle
        {
            Position = row.Position + new Vector2(0, (Sizes.RowHeight - ColorThumbSize) / 2),
            Size = new Vector2(row.Size.X, ColorThumbSize)
        };
        var id = Ui.GetId("Hue"u8);
        _ = PressControl(
            id,
            strip,
            out _,
            out var isHeld);
        _ = FocusControl(id, strip, out var isFocused);
        ref var hue = ref state.PickedColor.X;
        var old = hue;
        if (isHeld)
        {
            hue = GetShareUnderMouse(ref state, strip).X;
        }
        else if (ui.Keys.Id == id)
        {
            hue = MoveWithKeys(
                ui.Keys,
                hue,
                HueStep,
                0,
                1);
        }

        Ui.AddHueStrip(strip, ColorThumbSize / 2);
        DrawColorThumb(
            strip,
            new Vector2(hue, 0),
            StudioUiColorFunctions.FromHueSaturationBrightness(new Vector3(hue, 1, 1), byte.MaxValue),
            isFocused);
        return hue != old;
    }

    private static void EditHex(
        ref StudioUiState state,
        ref ColorSrgb color,
        in StudioUiColorFieldOptions options)
    {
        if (!TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, Sizes.RowHeight), out var field))
        {
            return;
        }

        var id = Ui.GetId("Hex"u8);
        var isOwner = OwnNumberText(
            ref state,
            id,
            field,
            out var isNew);
        if (!isOwner || isNew)
        {
            StudioUiColorFunctions.WriteHex(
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
            GetTextArea(field, default),
            ref isOwner ? ref state.NumberText : ref state.ShownText,
            default,
            out var isFocused);
        if (!isOwner)
        {
            return;
        }

        if (isTyped)
        {
            _ = StudioUiColorFunctions.TryReadHex(state.NumberText, options.HasOpacity, ref color);
        }

        if (!isFocused)
        {
            state.NumberTextId = 0;
        }
    }

    private static Vector2 GetShareUnderMouse(ref StudioUiState state, in UiRectangle area)
    {
        ref var ui = ref Ui.State;
        var travel = Vector2.Max(area.Size - new Vector2(ColorThumbSize), Vector2.One);
        var share = (ui.MousePosition - area.Position - new Vector2(ColorThumbSize / 2)) / travel;
        return Vector2.Clamp(share, Vector2.Zero, Vector2.One);
    }

    private static void DrawColorThumb(
        in UiRectangle area,
        Vector2 share,
        ColorSrgb color,
        bool isFocused)
    {
        var travel = Vector2.Max(area.Size - new Vector2(ColorThumbSize), Vector2.Zero);
        var thumb = new UiRectangle
        {
            Position = area.Position + (travel * share),
            Size = new Vector2(ColorThumbSize)
        };
        DrawColorDisc(thumb, ColorThumbSize, isFocused ? Ui.Colors.Accent : Ui.Colors.BackgroundViewport);
        DrawColorDisc(thumb, ColorThumbRing, Ui.Colors.Text);
        DrawColorDisc(thumb, ColorThumbInside, color);
    }

    private static void DrawColorDisc(
        in UiRectangle thumb,
        float size,
        ColorSrgb color)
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
        ColorSrgb color,
        in StudioUiColorFieldOptions options,
        bool isLit)
    {
        AddBorderedRectangle(
            button,
            Sizes.RadiusMedium,
            isLit ? Ui.Colors.Divider : Ui.Colors.BackgroundRaised,
            Ui.Colors.BorderStrong);
        var swatch = new UiRectangle
        {
            Position = button.Position + new Vector2(SwatchLeft, SwatchTop),
            Size = new Vector2(Sizes.Icon)
        };
        AddRoundRectangle(swatch, Sizes.RadiusSmall, color with { A = byte.MaxValue });
        if (options.HasOpacity)
        {
            DrawOpacity(swatch, color);
        }

        AddBorderedRectangle(
            swatch,
            Sizes.RadiusSmall,
            default,
            Ui.Colors.BorderStrong);
        ref var state = ref State;
        StudioUiColorFunctions.WriteHex(ref state.ShownText, color, options.HasOpacity);
        var top = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
        Ui.AddText(
            button.Position + new Vector2(SwatchValueLeft, top),
            state.ShownText,
            UiTextStyle.Value,
            ControlTextColor);
    }

    private static void DrawOpacity(in UiRectangle swatch, ColorSrgb color)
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
            Ui.AddRectangle(cell, (column + row) % 2 == 0 ? Ui.Colors.Text : Ui.Colors.TextMuted);
        }

        Ui.AddRectangle(half, color);
    }
}
